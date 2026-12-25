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
		public Patient(string Name, DateOnly DateOfBirth, Gender Gender, string ContactNumber, string Email, string Address, string EmergencyContact, string MedicalHistory, string Allergies, BloodType BloodType)
		{
			this.Name = Name;
			this.DateOfBirth = DateOfBirth;
			this.Gender = Gender;
			this.ContactNumber = ContactNumber;
			this.Email = Email;
			this.Address = Address;
			this.EmergencyContact = EmergencyContact;
			this.MedicalHistory = MedicalHistory;
			this.Allergies = Allergies;
			this.BloodType = BloodType;
		}


		public void Update(string Name, DateOnly DateOfBirth, Gender Gender, string ContactNumber, string Email, string Address, string EmergencyContact, string MedicalHistory, string Allergies, BloodType BloodType)
		{
			this.Name = Name;
			this.DateOfBirth = DateOfBirth;
			this.Gender = Gender;
			this.ContactNumber = ContactNumber;
			this.Email = Email;
			this.Address = Address;
			this.EmergencyContact = EmergencyContact;
			this.MedicalHistory = MedicalHistory;
			this.Allergies = Allergies;
			this.BloodType = BloodType;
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
