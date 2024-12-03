using AutoMapper;
using MediatR;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Interfaces;

namespace AppointmentMicroservice.Queries
{
	public class GetAppointmentQueryHandler : IRequestHandler<GetAppointmentQuery, AppointmentDto>
	{
		private readonly IMapper _mapper;
		private readonly IAppointmentRepository _patientRepository;

		public GetAppointmentQueryHandler(IMapper mapper, IAppointmentRepository patientRepository)
		{
			_mapper = mapper;
			_patientRepository = patientRepository;
		}

		public async Task<AppointmentDto> Handle(GetAppointmentQuery request, CancellationToken cancellationToken)
		{
			var patient = await _patientRepository.GetByAppointmentIdAsync(request.AppointmentId);
			return _mapper.Map<AppointmentDto>(patient);
		}
	
	}
}