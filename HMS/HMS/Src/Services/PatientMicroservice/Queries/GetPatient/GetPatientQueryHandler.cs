using AutoMapper;
using Common.Validations;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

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
			var patient = await _patientRepository.GetByPatientIdAsync(request.PatientId, cancellationToken) ?? throw ValidationCodes.ValidationException("Patient", ValidationCodes.Patient);
            return _mapper.Map<PatientDto>(patient);
		}
	
	}
}
