using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Interfaces;

namespace DoctorMicroservice.Commands
{
	public class UpsertDoctorCommandHandler:IRequestHandler<UpsertDoctorCommand, DoctorDto>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _doctorRepository;
		private readonly IMediator _mediator;
		
		public UpsertDoctorCommandHandler(IMapper mapper, IDoctorRepository doctorRepository, IMediator mediator )
		{
			_mapper = mapper;
			_doctorRepository = doctorRepository;
			_mediator = mediator;
		}

		public async Task<DoctorDto> Handle(UpsertDoctorCommand request, CancellationToken cancellationToken)
		{
			var existingDoctor = await _doctorRepository.GetByDoctorIdAsync(request.DoctorID);

			if (existingDoctor is not null)
			{
				existingDoctor.Update(request.Name,request.Specialization1,request.LicenseNumber,request.ContactInfo,request.HospitalAffiliation);

				await _doctorRepository.UpdateEntitiesAsync(existingDoctor);

				return _mapper.Map<DoctorDto>(existingDoctor);
			}

			else
			{
				var doctor = new Doctor(request.Name,request.Specialization1,request.LicenseNumber,request.ContactInfo,request.HospitalAffiliation);

				await _doctorRepository.AddEntitiesAsync(doctor);

				return _mapper.Map<DoctorDto>(doctor);
			}
		}
	}
}
