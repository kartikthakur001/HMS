using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace PatientMicroservice.Commands
{
	public class UpsertPatientCommandHandler : IRequestHandler<UpsertPatientCommand, Guid>
	{
		private readonly IPatientRepository _patientRepository;

		public UpsertPatientCommandHandler(IPatientRepository patientRepository)
		{
			_patientRepository = patientRepository;
		}

		public async Task<Guid> Handle(UpsertPatientCommand request, CancellationToken cancellationToken)
		{
			var existingPatient = await _patientRepository.GetByPatientIdAsync(request.PatientID, cancellationToken);

			if (existingPatient is not null)
			{
				existingPatient.Update(request.Name, request.DateOfBirth, request.GenderType, request.ContactNumber, request.Email, request.Address, request.EmergencyContact, request.MedicalHistory, request.Allergies, request.BloodGroupType);

				await _patientRepository.UpdateEntitiesAsync(existingPatient, cancellationToken);

				return existingPatient.PatientId;
			}

			else if(request.PatientID == Guid.Empty)
			{
				var patient = new Patient(request.Name, request.DateOfBirth, request.GenderType, request.ContactNumber, request.Email, request.Address, request.EmergencyContact, request.MedicalHistory, request.Allergies, request.BloodGroupType);

				await _patientRepository.AddEntitiesAsync(patient, cancellationToken);

				return patient.PatientId;
			}
			else
			{
				throw new KeyNotFoundException("Patient's Record not found.");
			}

		}
	}
}
