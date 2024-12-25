using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using PatientClient;
using DoctorClient;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandHandler : IRequestHandler<UpsertAppointmentCommand, AppointmentDto>
	{
		private readonly IMapper _mapper;
		private readonly IAppointmentRepository _AppointmentRepository;
		private readonly IPatientServiceClient _patientServiceClient;
		private readonly IDoctorServiceClient _doctorServiceClient;

		public UpsertAppointmentCommandHandler(IMapper mapper, IAppointmentRepository AppointmentRepository, IPatientServiceClient patientServiceClient, IDoctorServiceClient doctorServiceClient)
		{
			_mapper = mapper;
			_AppointmentRepository = AppointmentRepository;
			_patientServiceClient = patientServiceClient;
			_doctorServiceClient = doctorServiceClient;
		}

		public async Task<AppointmentDto> Handle(UpsertAppointmentCommand request, CancellationToken cancellationToken)
		{
			try
			{
				var p = _patientServiceClient.GetPatientDataByIdAsync(request.PatientID, cancellationToken);
				var d = _doctorServiceClient.GetDoctorByIdAsync(request.DoctorID, cancellationToken);

				if (d.Result != null && p.Result != null)
				{
					DateOnly date = DateOnly.FromDateTime(request.AppointmentDateTime);
					TimeOnly time = TimeOnly.FromDateTime(request.AppointmentDateTime);
					var schedule = d.Result.Schedules.FirstOrDefault(s => s.Date == date && s.StartTime <=time && s.EndTime >= time);
					if (schedule is null ||schedule.IsAvailable == false)
					{
						throw new KeyNotFoundException("Doctor is not available at this time");
					}
					var existingAppointment = await _AppointmentRepository.GetByAppointmentIdAsync(request.AppointmentID);

					if (existingAppointment is not null)
					{
						existingAppointment.Update(request.PatientID, p.Result.Name, request.DoctorID, d.Result.Name, request.ReasonforVisit, request.AppointmentDateTime, request.Status);

						await _AppointmentRepository.UpdateEntitiesAsync(existingAppointment);

						return _mapper.Map<AppointmentDto>(existingAppointment);
					}

					else if (request.AppointmentID == Guid.Empty)
					{
						var Appointments = new Appointment(request.PatientID, p.Result.Name, request.DoctorID, d.Result.Name, request.ReasonforVisit, request.AppointmentDateTime, request.Status);

						await _AppointmentRepository.AddEntitiesAsync(Appointments);

						return _mapper.Map<AppointmentDto>(Appointments);
					}

					else
					{
						throw new KeyNotFoundException("Appointment's Record does not exist");
					}
				}
				throw new KeyNotFoundException("Doctor or Patient's Record does not exist");
			}
			catch (Exception ex)
			{
				throw new ArgumentNullException(ex.Message);
			}
		}
	}
}
