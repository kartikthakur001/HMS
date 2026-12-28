using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.Queries
{
	public class GetAllDoctorsQueryHandler : IRequestHandler<GetAllDoctorsQuery, List<DoctorDto>>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _doctorRepository;

		public GetAllDoctorsQueryHandler(IMapper mapper, IDoctorRepository doctorRepository)
		{
			_mapper = mapper;
			_doctorRepository = doctorRepository;
		}

		public async Task<List<DoctorDto>> Handle(GetAllDoctorsQuery request, CancellationToken cancellationToken)
		{
			var doctors = await _doctorRepository.GetAllAsync(cancellationToken);
			return _mapper.Map<List<DoctorDto>>(doctors);
		}
	}
}
