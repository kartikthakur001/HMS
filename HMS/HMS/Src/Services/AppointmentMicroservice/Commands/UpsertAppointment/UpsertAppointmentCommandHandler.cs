using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using PatientClient;
using DoctorClient;
using Common.Validations;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandHandler : IRequestHandler<UpsertAppointmentCommand, Guid>
	{
		private readonly IAppointmentRepository _AppointmentRepository;
		private readonly IPatientServiceClient _patientServiceClient;
		private readonly IDoctorServiceClient _doctorServiceClient;

		public UpsertAppointmentCommandHandler(IMapper mapper, IAppointmentRepository AppointmentRepository, IPatientServiceClient patientServiceClient, IDoctorServiceClient doctorServiceClient)
		{
			_AppointmentRepository = AppointmentRepository;
			_patientServiceClient = patientServiceClient;
			_doctorServiceClient = doctorServiceClient;
		}

		public async Task<Guid> Handle(UpsertAppointmentCommand request, CancellationToken cancellationToken)
		{
			try
			{
				var d = _doctorServiceClient.GetDoctorByIdAsync(request.DoctorID, cancellationToken);

				if (d.Result is null)
				{
					throw ValidationCodes.ValidationException("Doctor", ValidationCodes.Doctor);
				}

				var p = _patientServiceClient.GetPatientDataByIdAsync(request.PatientID, cancellationToken);

				if (p.Result is null)
				{
					throw ValidationCodes.ValidationException("Patient", ValidationCodes.Patient);
				}

				DateOnly date = DateOnly.FromDateTime(request.AppointmentDateTime);
				TimeOnly time = TimeOnly.FromDateTime(request.AppointmentDateTime);

				var schedule = d.Result.Schedules.FirstOrDefault(s => s.Date == date && s.StartTime <= time && s.EndTime >= time);

				if (schedule is null || !schedule.IsAvailable)
				{
					throw ValidationCodes.ValidationException("DoctorNotAvailable", ValidationCodes.DoctorNotAvailable);
				}
				var existingAppointment = await _AppointmentRepository.FindForUpdateAsync(request.AppointmentID, cancellationToken);

				if (existingAppointment is not null)
				{
					existingAppointment.Update(request.PatientID, p.Result.Name, request.DoctorID, d.Result.Name, request.ReasonforVisit, request.AppointmentDateTime, request.StatusType);

					await _AppointmentRepository.UpdateEntitiesAsync(existingAppointment);

					return existingAppointment.AppointmentID;
				}

				else if (request.AppointmentID == Guid.Empty)
				{
					var Appointments = new Appointment(request.PatientID, p.Result.Name, request.DoctorID, d.Result.Name, request.ReasonforVisit, request.AppointmentDateTime, request.StatusType);

					await _AppointmentRepository.AddEntitiesAsync(Appointments);

					return Appointments.AppointmentID;
				}

				else
				{
					throw ValidationCodes.ValidationException("Appointment", ValidationCodes.Appointment);
				}
			}
			catch (Exception ex)
			{
				throw new ArgumentNullException(ex.Message);
			}
		}
	}
}
