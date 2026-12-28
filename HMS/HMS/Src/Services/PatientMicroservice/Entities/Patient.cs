using Common.Enums;

namespace PatientMicroservice.Entities
{
	public class Patient
	{
		public Guid PatientId { get; set; }
		public string? Name { get; private set; }
		public DateOnly DateOfBirth { get; private set; }
		public Gender Gender { get; private set; }
		public string? ContactNumber { get; private set; }
		public string? Email { get; private set; }
		public string? Address { get; private set; }
		public string? EmergencyContact { get; private set; }
		public string? MedicalHistory { get; private set; }
		public string? Allergies { get; private set; }
		public BloodType BloodType { get; private set; }
		public Prescription? Prescription { get; set; }
		public MedicalRecord? MedicalRecord { get; set; }

		private Patient()
		{
		}
		public Patient(PatientDetails details)
		{
			Update(details);
		}

		public void Update(PatientDetails details)
		{
			Name = details.Name;
			DateOfBirth = details.DateOfBirth;
			Gender = details.Gender;
			ContactNumber = details.ContactNumber;
			Email = details.Email;
			Address = details.Address;
			EmergencyContact = details.EmergencyContact;
			MedicalHistory = details.MedicalHistory;
			Allergies = details.Allergies;
			BloodType = details.BloodType;
		}

		public void AddMedicalRecord(MedicalRecord MedicalRecord)
		{
			this.MedicalRecord = MedicalRecord;
		}

		public const string AnonymizedName = "Removed patient";

		/// <summary>
		/// Wipes the fields that identify the person (name, date of birth, phone, email, address, emergency contact)
		/// and keeps the clinical record (gender, medical history, allergies, blood type, prescription, medical record).
		/// Used when a disabled patient account is purged.
		/// </summary>
		public void Anonymize()
		{
			Name = AnonymizedName;
			DateOfBirth = default;
			ContactNumber = null;
			Email = null;
			Address = null;
			EmergencyContact = null;
		}

		public void AddPrescription(Prescription Prescription)
		{
			this.Prescription = Prescription;
		}
	}


}
