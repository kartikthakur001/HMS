using Common.Enums;

namespace PatientMicroservice.Entities
{
	public class Patient
	{
		public Guid PatientId { get; set; }
		public string Name { get; set; }
		public DateOnly DateOfBirth { get; set; }
		public Gender Gender { get; set; }
		public string ContactNumber { get; set; }
		public string Email { get; set; }
		public string Address { get; set; }
		public string EmergencyContact { get; set; }
		public string MedicalHistory { get; set; }
		public string Allergies { get; set; }
		public BloodType BloodType { get; set; }
		public Prescription? prescription { get; set; }
		public MedicalRecord? medicalRecord { get; set; }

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

		public void AddMedicalRecord(MedicalRecord medicalRecord)
		{
			this.medicalRecord = medicalRecord;
		}

		public void AddPrescription(Prescription prescription)
		{
			this.prescription = prescription;
		}
	}


}
