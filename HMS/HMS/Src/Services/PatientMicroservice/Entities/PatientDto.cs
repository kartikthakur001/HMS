using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PatientMicroservice.Entities
{
	public class PatientDto
	{
		public Guid PatientId { get; set; }
		public string Name { get; init; } = string.Empty;
		public DateOnly DateOfBirth { get; init; }
		public string Gender { get; init; }= string.Empty;
		public string ContactNumber { get; init; }= string.Empty;
		public string Email { get; init; }= string.Empty;
		public string Address { get; init; }= string.Empty;
		public string EmergencyContact { get; init; }= string.Empty;
		public string BloodType { get; init; } = string.Empty;
		public string Allergies { get; init; }= string.Empty;
		public string MedicalHistory { get; init; }= string.Empty;
		public Prescription? prescription { get; init; }
		public MedicalRecord? medicalRecord { get; init;}
	}
}
