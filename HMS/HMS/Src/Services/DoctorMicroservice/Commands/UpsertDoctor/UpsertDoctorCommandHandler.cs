using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.Commands
{
	public class UpsertDoctorCommandHandler : IRequestHandler<UpsertDoctorCommand, DoctorDto>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _doctorRepository;

		public UpsertDoctorCommandHandler(IMapper mapper, IDoctorRepository doctorRepository)
		{
			_mapper = mapper;
			_doctorRepository = doctorRepository;
		}

		public async Task<DoctorDto> Handle(UpsertDoctorCommand request, CancellationToken cancellationToken)
		{
			var existingDoctor = await _doctorRepository.GetByDoctorIdAsync(request.DoctorID);

			if (existingDoctor is not null)
			{
				existingDoctor.Update(request.Name, request.Specialization, request.LicenseNumber, request.ContactInfo, request.HospitalAffiliation);

				await _doctorRepository.UpdateEntitiesAsync(existingDoctor);

				return _mapper.Map<DoctorDto>(existingDoctor);
			}

			else if (request.DoctorID == Guid.Empty)
			{
				var doctor = new Doctor(request.Name, request.Specialization, request.LicenseNumber, request.ContactInfo, request.HospitalAffiliation);

				await _doctorRepository.AddEntitiesAsync(doctor);

				return _mapper.Map<DoctorDto>(doctor);
			}
			else
			{
				throw new KeyNotFoundException("Doctor Record does not exist");
			}
		}
	}
}
