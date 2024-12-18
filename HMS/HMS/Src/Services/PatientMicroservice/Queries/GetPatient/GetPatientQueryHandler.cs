using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Interfaces;

namespace PatientMicroservice.Queries
{
	public class GetPatientQueryHandler : IRequestHandler<GetPatientQuery, PatientDto>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _patientRepository;

		public GetPatientQueryHandler(IMapper mapper, IPatientRepository patientRepository)
		{
			_mapper = mapper;
			_patientRepository = patientRepository;
		}

		public async Task<PatientDto> Handle(GetPatientQuery request, CancellationToken cancellationToken)
		{
			var patient = await _patientRepository.GetByPatientIdAsync(request.PatientId);
			return _mapper.Map<PatientDto>(patient);
		}
	
	}
}
