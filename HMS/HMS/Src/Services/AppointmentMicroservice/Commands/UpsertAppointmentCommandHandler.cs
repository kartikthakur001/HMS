using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Interfaces;
using PatientClient;
using DoctorClient;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandHandler : IRequestHandler<UpsertAppointmentCommand, AppointmentDto>
	{
		private readonly IMapper _mapper;
		private readonly IAppointmentRepository _AppointmentRepository;
		private readonly IMediator _mediator;
		private readonly IPatientServiceClient _patientServiceClient;

		private readonly IDoctorServiceClient _doctorServiceClient;


		public UpsertAppointmentCommandHandler(IMapper mapper, IAppointmentRepository AppointmentRepository, IPatientServiceClient patientServiceClient, IDoctorServiceClient doctorServiceClient, IMediator mediator)
		{
			_mapper = mapper;
			_AppointmentRepository = AppointmentRepository;
			_mediator = mediator;
			_patientServiceClient = patientServiceClient;
			_doctorServiceClient = doctorServiceClient;
		}

		public async Task<AppointmentDto?> Handle(UpsertAppointmentCommand request, CancellationToken cancellationToken)
		{
			try
			{
				var p = _patientServiceClient.GetPatientDataByIdAsync(request.PatientID, cancellationToken);
				var d = _doctorServiceClient.GetDoctorByIdAsync(request.DoctorID, cancellationToken);

				if (d.Result != null && p.Result != null)
				{
					var existingAppointment = await _AppointmentRepository.GetByAppointmentIdAsync(request.AppointmentID);

					if (existingAppointment is not null)
					{
						existingAppointment.Update(request.PatientID, p.Result.Name, request.DoctorID, d.Result.Name, request.ReasonforVisit, request.AppointmentDateTime, request.Status);

						await _AppointmentRepository.UpdateEntitiesAsync(existingAppointment);

						return _mapper.Map<AppointmentDto>(existingAppointment);
					}

					else
					{
						var Appointments = new Appointment(request.PatientID, p.Result.Name, request.DoctorID, d.Result.Name, request.ReasonforVisit, request.AppointmentDateTime, request.Status);

						await _AppointmentRepository.AddEntitiesAsync(Appointments);

						return _mapper.Map<AppointmentDto>(Appointments);
					}
				}
				var t = new Appointment
				{
					Status = Status.NotBooked
				};
				return _mapper.Map<AppointmentDto>(t);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"JSON Error: {ex.Message}");
				var t = new Appointment
				{
					Status = Status.NotBooked
				};
				return _mapper.Map<AppointmentDto>(t);
			}
		}
	}
}
