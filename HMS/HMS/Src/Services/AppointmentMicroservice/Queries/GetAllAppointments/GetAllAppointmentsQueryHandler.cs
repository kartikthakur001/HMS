using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;

namespace AppointmentMicroservice.Queries
{
	public class GetAllAppointmentsQueryHandler : IRequestHandler<GetAllAppointmentsQuery, List<AppointmentDto>>
	{
		private readonly IMapper _mapper;
		private readonly IAppointmentRepository _AppointmentRepository;

		public GetAllAppointmentsQueryHandler(IMapper mapper, IAppointmentRepository AppointmentRepository)
		{
			_mapper = mapper;
			_AppointmentRepository = AppointmentRepository;
		}

		public async Task<List<AppointmentDto>> Handle(GetAllAppointmentsQuery request, CancellationToken cancellationToken)
		{
			var Appointments = await _AppointmentRepository.GetAllAppointmentsAsync(cancellationToken);
			return _mapper.Map<List<AppointmentDto>>(Appointments);
		}
	}
}
