using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PatientMicroservice.Entities
{
	public class PatientDto
	{
		public Guid PatientId { get; set; }
		public string Name { get; init; }
		public DateTime DateOfBirth { get; init; }
		public string Gender { get; init; }
		public string ContactNumber { get; init; }
		public string Email { get; init; }
		public string Address { get; init; }
		public string EmergencyContact { get; init; }
		public string MedicalHistory { get; init; }
		public string Allergies { get; init; }
		
		[JsonConverter(typeof(JsonStringEnumConverter))]
		public BloodType BloodType { get; init; }
		public Prescription? prescription {get; init;}
		public MedicalRecord? medicalRecord { get; init;}
	}
}
