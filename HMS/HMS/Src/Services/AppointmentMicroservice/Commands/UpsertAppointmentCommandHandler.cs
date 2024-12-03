using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Interfaces;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandHandler:IRequestHandler<UpsertAppointmentCommand, AppointmentDto>
	{
		private readonly IMapper _mapper;
		private readonly IAppointmentRepository _AppointmentRepository;
		private readonly IMediator _mediator;
		
		public UpsertAppointmentCommandHandler(IMapper mapper, IAppointmentRepository AppointmentRepository, IMediator mediator )
		{
			_mapper = mapper;
			_AppointmentRepository = AppointmentRepository;
			_mediator = mediator;
		}

		public async Task<AppointmentDto> Handle(UpsertAppointmentCommand request, CancellationToken cancellationToken)
		{
			var existingAppointment = await _AppointmentRepository.GetByAppointmentIdAsync(request.AppointmentID);

			if (existingAppointment is not null)
			{
				existingAppointment.Update(request.PatientID,request.DoctorID,request.AppointmentDateTime,request.Status);

				await _AppointmentRepository.UpdateEntitiesAsync(existingAppointment);

				return _mapper.Map<AppointmentDto>(existingAppointment);
			}

			else
			{
				var Appointments = new Appointment(request.PatientID,request.DoctorID,request.AppointmentDateTime,request.Status);

				await _AppointmentRepository.AddEntitiesAsync(Appointments);

				return _mapper.Map<AppointmentDto>(Appointments);
			}
		}
	}
}
