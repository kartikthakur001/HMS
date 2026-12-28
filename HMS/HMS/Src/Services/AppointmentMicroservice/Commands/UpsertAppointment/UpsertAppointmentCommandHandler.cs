using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using PatientClient;
using DoctorClient;
using Common.Validations;
using Common.Enums;
using Common.Scheduling;
using DoctorClient.DTOs;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandHandler : IRequestHandler<UpsertAppointmentCommand, Guid>
	{
		private readonly IAppointmentRepository _AppointmentRepository;
		private readonly IPatientServiceClient _patientServiceClient;
		private readonly IDoctorServiceClient _doctorServiceClient;

		private readonly ISlotReservations _slots;
		private readonly TimeProvider _timeProvider;

		public UpsertAppointmentCommandHandler(IMapper mapper, IAppointmentRepository AppointmentRepository, IPatientServiceClient patientServiceClient, IDoctorServiceClient doctorServiceClient, ISlotReservations slots, TimeProvider timeProvider)
		{
			_slots = slots;
			_timeProvider = timeProvider;
			_AppointmentRepository = AppointmentRepository;
			_patientServiceClient = patientServiceClient;
			_doctorServiceClient = doctorServiceClient;
		}

		public async Task<Guid> Handle(UpsertAppointmentCommand request, CancellationToken cancellationToken)
		{
			try
			{
				var doctor = await _doctorServiceClient.GetDoctorByIdAsync(request.DoctorID, cancellationToken);

				if (doctor is null)
				{
					throw ValidationCodes.ValidationException("Doctor", ValidationCodes.Doctor);
				}

				var patient = await _patientServiceClient.GetPatientDataByIdAsync(request.PatientID, cancellationToken);

				if (patient is null)
				{
					throw ValidationCodes.ValidationException("Patient", ValidationCodes.Patient);
				}

				var existingAppointment = await _AppointmentRepository.FindForUpdateAsync(request.AppointmentID, cancellationToken);
				var appointmentId = existingAppointment?.AppointmentID ?? (request.AppointmentID == Guid.Empty ? Guid.NewGuid() : request.AppointmentID);

				var reservedMinutes = await ReserveIfNeededAsync(doctor, request, existingAppointment, appointmentId, cancellationToken);

				// The slot may now be held, so the save that uses it must finish even if the caller has gone.
				if (existingAppointment is not null)
				{
					existingAppointment.Update(request.PatientID, patient.Name, request.DoctorID, doctor.Name, request.ReasonforVisit, request.AppointmentDateTime, request.StatusType);
					if (reservedMinutes is int movedMinutes)
					{
						existingAppointment.SetDuration(movedMinutes);
					}

					await _AppointmentRepository.UpdateEntitiesAsync(existingAppointment, CancellationToken.None);

					return existingAppointment.AppointmentID;
				}

				else if (request.AppointmentID == Guid.Empty)
				{
					var Appointments = new Appointment(request.PatientID, patient.Name, request.DoctorID, doctor.Name, request.ReasonforVisit, request.AppointmentDateTime, request.StatusType)
					{
						AppointmentID = appointmentId,
					};
					SetLengthAndFee(Appointments, reservedMinutes, doctor);

					await _AppointmentRepository.AddEntitiesAsync(Appointments, CancellationToken.None);

					return Appointments.AppointmentID;
				}

				else
				{
					throw ValidationCodes.ValidationException("Appointment", ValidationCodes.Appointment);
				}
			}
			catch (Exception ex) when (ex is not (BookingRefusedException or OperationCanceledException))
			{
				throw new ArgumentNullException(ex.Message);
			}
		}

		private static bool HoldsSlot(Status status) => status is not (Status.Cancelled or Status.NotBooked);

		// Only a new booking is priced, from the stored doctor, never from the caller.
		private static void SetLengthAndFee(Appointment appointment, int? minutes, DoctorDto doctor)
		{
			if (minutes is not int booked) return;

			appointment.SetDuration(booked);
			appointment.SetFee(booked == SlotPlanner.LongVisitMinutes ? doctor.Fee40Minutes : doctor.Fee20Minutes);
		}

		/// <returns>The length of the visit reserved, or null when the appointment keeps the time it has.</returns>
		private async Task<int?> ReserveIfNeededAsync(DoctorDto doctor, UpsertAppointmentCommand request, Appointment? existing, Guid appointmentId, CancellationToken cancellationToken)
		{
			// A status change on an appointment that stays where it is needs no slot check.
			var keepsItsTime = existing is not null
				&& existing.TakesTime
				&& existing.AppointmentDateTime == request.AppointmentDateTime
				&& (request.DurationMinutes ?? existing.DurationMinutes) == existing.DurationMinutes;
			if (keepsItsTime || !HoldsSlot(request.StatusType))
			{
				return null;
			}

			// The cutoff is for new bookings; a doctor may still move one that exists.
			if (existing is null)
			{
				RefuseIfTooSoon(request.AppointmentDateTime);
			}

			var minutes = request.DurationMinutes ?? existing?.DurationMinutes ?? SlotPlanner.DefaultVisitMinutes;
			await ReserveSlotAsync(doctor, request, appointmentId, minutes, cancellationToken);
			return minutes;
		}

		private void RefuseIfTooSoon(DateTime startsAt)
		{
			if (startsAt < ClinicClock.Now(_timeProvider) + SlotPlanner.BookingCutoff)
			{
				throw new BookingRefusedException("Book at least 1 hour before the visit starts.");
			}
		}

		private async Task ReserveSlotAsync(DoctorDto doctor, UpsertAppointmentCommand request, Guid appointmentId, int minutes, CancellationToken cancellationToken)
		{
			var startsAt = request.AppointmentDateTime;
			var working = doctor.Schedules.Where(s => s.IsAvailable).Select(s => new TimeRange(s.Date, s.StartTime, s.EndTime));
			var blocked = doctor.BlockedTimes.Select(b => b.ToRange()).ToList();
			if (!SlotPlanner.Starts(working, blocked, minutes).Contains(startsAt))
			{
				throw ValidationCodes.ValidationException("DoctorNotAvailable", ValidationCodes.DoctorNotAvailable);
			}

			// Appointments already saved, including any made before holds were recorded.
			var others = (await _AppointmentRepository.GetByDoctorFromDatabaseAsync(request.DoctorID, cancellationToken))
				.Where(a => a.AppointmentID != appointmentId && a.TakesTime)
				.ToList();
			if (others.Any(a => SlotPlanner.Clashes(a.AppointmentDateTime, a.DurationMinutes ?? SlotPlanner.DefaultVisitMinutes, startsAt, minutes)))
			{
				throw new SlotTakenException();
			}

			if (others.Any(a => a.PatientID == request.PatientID && a.AppointmentDateTime.Date == startsAt.Date))
			{
				throw AlreadyBookedThatDay();
			}

			// And the atomic part, for two requests that both passed the checks above.
			var result = await _slots.TryHoldAsync(request.DoctorID, new SlotRequest(appointmentId, request.PatientID, startsAt, minutes), async (holderId, heldStart, token) =>
			{
				var current = await _AppointmentRepository.GetByDoctorFromDatabaseAsync(request.DoctorID, token);
				var holder = current.FirstOrDefault(a => a.AppointmentID == holderId);
				if (holder is null)
				{
					return SlotHolderState.Missing;
				}

				return holder.TakesTime && holder.AppointmentDateTime == heldStart ? SlotHolderState.Holding : SlotHolderState.Released;
			}, cancellationToken);

			if (result != SlotHoldResult.Held)
			{
				throw result == SlotHoldResult.PatientAlreadyBooked ? AlreadyBookedThatDay() : new SlotTakenException();
			}
		}

		private static BookingRefusedException AlreadyBookedThatDay() =>
			new("Only one booking with a doctor per day. Cancel the other one first.");
	}
}
