using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using Common.Validations;

namespace DoctorMicroservice.Queries
{
	public class GetDoctorQueryHandler : IRequestHandler<GetDoctorQuery, DoctorDto>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _doctorRepository;

		public GetDoctorQueryHandler(IMapper mapper, IDoctorRepository doctorRepository)
		{
			_mapper = mapper;
			_doctorRepository = doctorRepository;
		}

		public async Task<DoctorDto> Handle(GetDoctorQuery request, CancellationToken cancellationToken)
		{
			var doctor = await _doctorRepository.GetByDoctorIdAsync(request.DoctorId, cancellationToken) ?? throw ValidationCodes.ValidationException("Doctor", ValidationCodes.Doctor);
            return _mapper.Map<DoctorDto>(doctor);
		}
	}
}