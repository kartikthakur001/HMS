using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace PatientMicroservice.Commands
{
	public class UpsertPatientCommandHandler : IRequestHandler<UpsertPatientCommand, PatientDto>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _patientRepository;

		public UpsertPatientCommandHandler(IMapper mapper, IPatientRepository patientRepository)
		{
			_mapper = mapper;
			_patientRepository = patientRepository;
		}

		public async Task<PatientDto> Handle(UpsertPatientCommand request, CancellationToken cancellationToken)
		{
			var existingPatient = await _patientRepository.GetByPatientIdAsync(request.PatientID);

			if (existingPatient is not null)
			{
				existingPatient.Update(request.Name, request.DateOfBirth, request.Gender, request.ContactNumber, request.Email, request.Address, request.EmergencyContact, request.MedicalHistory, request.Allergies, request.BloodType);

				await _patientRepository.UpdateEntitiesAsync(existingPatient);

				return _mapper.Map<PatientDto>(existingPatient);
			}

			else if(request.PatientID == Guid.Empty)
			{
				var patients = new Patient(request.Name, request.DateOfBirth, request.Gender, request.ContactNumber, request.Email, request.Address, request.EmergencyContact, request.MedicalHistory, request.Allergies, request.BloodType);

				await _patientRepository.AddEntitiesAsync(patients);

				return _mapper.Map<PatientDto>(patients);
			}
			else
			{
				throw new KeyNotFoundException("Patient's Record not found.");
			}

		}
	}
}
