using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Interfaces;

namespace PatientMicroservice.Commands
{
	public class UpsertPatientCommandHandler:IRequestHandler<UpsertPatientCommand, PatientDto>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _patientRepository;
		private readonly IMediator _mediator;
		
		public UpsertPatientCommandHandler(IMapper mapper, IPatientRepository patientRepository, IMediator mediator )
		{
			_mapper = mapper;
			_patientRepository = patientRepository;
			_mediator = mediator;
		}

		public async Task<PatientDto> Handle(UpsertPatientCommand request, CancellationToken cancellationToken)
		{
			var existingProduct = await _patientRepository.GetByPatientIdAsync(request.PatientID);

			if (existingProduct is not null)
			{
				existingProduct.Update(request.Name, request.DateOfBirth, request.Gender, request.ContactNumber, request.Email, request.Address, request.EmergencyContact, request.MedicalHistory, request.Allergies, request.BloodType);

				await _patientRepository.UpdateEntitiesAsync(existingProduct);

				return _mapper.Map<PatientDto>(existingProduct);
			}

			else
			{
				var patients = new Patient(request.Name, request.DateOfBirth, request.Gender, request.ContactNumber, request.Email, request.Address, request.EmergencyContact, request.MedicalHistory, request.Allergies, request.BloodType);

				await _patientRepository.AddEntitiesAsync(patients);

				return _mapper.Map<PatientDto>(patients);
			}
		}
	}
}
