namespace PatientClient.DTOs
{
	public class PatientDto
	{
		public Guid PatientId { get; set; }
		public required string Name { get; init; }
		public DateOnly DateOfBirth { get; init; }
		public required string Gender { get; init; }
		public required string ContactNumber { get; init; }
		public string Email { get; init; } = string.Empty;
		public required string Address { get; init; }
		public required string EmergencyContact { get; init; }
		public required string MedicalHistory { get; init; }
		public required string Allergies { get; init; }
		public string? BloodType { get; init; } = string.Empty;
		public Prescription? prescription { get; init; }
		public MedicalRecord? medicalRecord { get; init; }
	}
}
