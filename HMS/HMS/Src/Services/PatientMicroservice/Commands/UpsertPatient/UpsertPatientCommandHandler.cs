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

			var details = new PatientDetails
			{
				Name = request.Name,
				DateOfBirth = request.DateOfBirth,
				Gender = request.GenderType,
				ContactNumber = request.ContactNumber,
				Email = request.Email,
				Address = request.Address,
				EmergencyContact = request.EmergencyContact,
				MedicalHistory = request.MedicalHistory,
				Allergies = request.Allergies,
				BloodType = request.BloodGroupType,
			};

			if (existingPatient is not null)
			{
				existingPatient.Update(details);

				await _patientRepository.UpdateEntitiesAsync(existingPatient, cancellationToken);

				return existingPatient.PatientId;
			}

			else if(request.PatientID == Guid.Empty)
			{
				var patient = new Patient(details);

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
