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

		public UpsertAppointmentCommandHandler(IMapper mapper, IAppointmentRepository AppointmentRepository, IPatientServiceClient patientServiceClient, IDoctorServiceClient doctorServiceClient, ISlotReservations slots)
		{
			_slots = slots;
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

				// A status change on an appointment that stays where it is needs no slot check.
				var takesASlot = existingAppointment is null
					|| existingAppointment.AppointmentDateTime != request.AppointmentDateTime
					|| !HoldsSlot(existingAppointment.Status);

				if (takesASlot && HoldsSlot(request.StatusType))
				{
					await ReserveSlotAsync(doctor.Schedules, request, appointmentId, cancellationToken);
				}

				// The slot may now be held, so the save that uses it must finish even if the caller has gone.
				if (existingAppointment is not null)
				{
					existingAppointment.Update(request.PatientID, patient.Name, request.DoctorID, doctor.Name, request.ReasonforVisit, request.AppointmentDateTime, request.StatusType);

					await _AppointmentRepository.UpdateEntitiesAsync(existingAppointment, CancellationToken.None);

					return existingAppointment.AppointmentID;
				}

				else if (request.AppointmentID == Guid.Empty)
				{
					var Appointments = new Appointment(request.PatientID, patient.Name, request.DoctorID, doctor.Name, request.ReasonforVisit, request.AppointmentDateTime, request.StatusType)
					{
						AppointmentID = appointmentId,
					};

					await _AppointmentRepository.AddEntitiesAsync(Appointments, CancellationToken.None);

					return Appointments.AppointmentID;
				}

				else
				{
					throw ValidationCodes.ValidationException("Appointment", ValidationCodes.Appointment);
				}
			}
			catch (Exception ex) when (ex is not (SlotTakenException or OperationCanceledException))
			{
				throw new ArgumentNullException(ex.Message);
			}
		}

		private static bool HoldsSlot(Status status) => status is not (Status.Cancelled or Status.NotBooked);

		// A time on the boundary between two slots belongs to the one that starts then.
		private static ScheduleDto? SlotAt(IReadOnlyCollection<ScheduleDto> schedules, DateTime when)
		{
			var date = DateOnly.FromDateTime(when);
			var time = TimeOnly.FromDateTime(when);
			return schedules.FirstOrDefault(s => s.Date == date && s.StartTime <= time && time < s.EndTime)
				?? schedules.FirstOrDefault(s => s.Date == date && s.StartTime <= time && time == s.EndTime);
		}

		private async Task ReserveSlotAsync(IReadOnlyCollection<ScheduleDto> schedules, UpsertAppointmentCommand request, Guid appointmentId, CancellationToken cancellationToken)
		{
			var slot = SlotAt(schedules, request.AppointmentDateTime);
			if (slot is null || !slot.IsAvailable)
			{
				throw ValidationCodes.ValidationException("DoctorNotAvailable", ValidationCodes.DoctorNotAvailable);
			}

			bool InThisSlot(Appointment a) => HoldsSlot(a.Status) && SlotAt(schedules, a.AppointmentDateTime)?.ScheduleID == slot.ScheduleID;

			// Appointments already saved, including any made before slots recorded who holds them.
			var booked = await _AppointmentRepository.GetByDoctorFromDatabaseAsync(request.DoctorID, cancellationToken);
			if (booked.Any(a => a.AppointmentID != appointmentId && InThisSlot(a)))
			{
				throw new SlotTakenException();
			}

			// And the atomic part, for two requests that both passed the check above.
			var held = await _slots.TryHoldAsync(request.DoctorID, slot.ScheduleID, appointmentId, async (holderId, token) =>
			{
				var current = await _AppointmentRepository.GetByDoctorFromDatabaseAsync(request.DoctorID, token);
				var holder = current.FirstOrDefault(a => a.AppointmentID == holderId);
				if (holder is null)
				{
					return SlotHolderState.Missing;
				}

				return InThisSlot(holder) ? SlotHolderState.Holding : SlotHolderState.Released;
			}, cancellationToken);

			if (!held)
			{
				throw new SlotTakenException();
			}
		}
	}
}
