using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Interfaces;

namespace PatientMicroservice.Queries
{
	public class GetAllPatientsQueryHandler : IRequestHandler<GetAllPatientsQuery, List<PatientDto>>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _patientRepository;

		public GetAllPatientsQueryHandler(IMapper mapper, IPatientRepository patientRepository)
		{
			_mapper = mapper;
			_patientRepository = patientRepository;
		}

		public async Task<List<PatientDto>> Handle(GetAllPatientsQuery request, CancellationToken cancellationToken)
		{
			var patients = await _patientRepository.GetAllAsync();
			return _mapper.Map<List<PatientDto>>(patients);
		}
	}
}
