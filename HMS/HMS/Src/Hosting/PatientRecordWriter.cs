using AuthenticationMicroservice.Repository;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace Hms.Hosting
{
	/// <summary>
	/// Creates the patient record for a self sign-up. Only the sign-up details are set; address, emergency contact,
	/// medical history, allergies and blood type stay empty until the patient fills in their profile.
	/// </summary>
	public class PatientRecordWriter : IPatientRecordWriter
	{
		private readonly IPatientRepository _patients;

		public PatientRecordWriter(IPatientRepository patients)
		{
			_patients = patients;
		}

		public async Task<Guid> CreateAsync(NewPatientRecord record, CancellationToken cancellationToken)
		{
			var patient = new Patient(new PatientDetails
			{
				Name = record.Name,
				DateOfBirth = record.DateOfBirth,
				Gender = record.Gender,
				ContactNumber = record.ContactNumber,
				Email = record.Email,
				Address = string.Empty,
				EmergencyContact = string.Empty,
				MedicalHistory = string.Empty,
				Allergies = string.Empty,
				BloodType = default,
			});

			await _patients.AddEntitiesAsync(patient, cancellationToken);
			return patient.PatientId;
		}

		public Task DeleteAsync(Guid patientId, CancellationToken cancellationToken)
		{
			return _patients.DeleteAsync(patientId, cancellationToken);
		}
	}
}
