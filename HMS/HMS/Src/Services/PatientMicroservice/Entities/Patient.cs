using System.Text.Json.Serialization;
using Common.Enums;

namespace PatientMicroservice.Entities
{
	public class Patient
	{
		public Guid PatientId { get; set; }
		[JsonInclude]
		public string? Name { get; private set; }
		[JsonInclude]
		public DateOnly DateOfBirth { get; private set; }
		[JsonInclude]
		public Gender Gender { get; private set; }
		[JsonInclude]
		public string? ContactNumber { get; private set; }
		[JsonInclude]
		public string? Email { get; private set; }
		[JsonInclude]
		public string? Address { get; private set; }
		[JsonInclude]
		public string? EmergencyContact { get; private set; }
		[JsonInclude]
		public string? MedicalHistory { get; private set; }
		[JsonInclude]
		public string? Allergies { get; private set; }
		[JsonInclude]
		public BloodType BloodType { get; private set; }
		public Prescription? Prescription { get; set; }
		public MedicalRecord? MedicalRecord { get; set; }

		// The repository caches patients as JSON. The reader needs this constructor, and [JsonInclude] on each
		// private setter; without them a cached patient cannot be read back.
		[JsonConstructor]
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
