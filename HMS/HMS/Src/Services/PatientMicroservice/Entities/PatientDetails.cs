using Common.Enums;

namespace PatientMicroservice.Entities
{
	/// <summary>The details a patient record is created or updated with. Not stored as its own object.</summary>
	public sealed record PatientDetails
	{
		public required string Name { get; init; }
		public required DateOnly DateOfBirth { get; init; }
		public required Gender Gender { get; init; }
		public required string ContactNumber { get; init; }
		public required string Email { get; init; }
		public required string Address { get; init; }
		public required string EmergencyContact { get; init; }
		public required string MedicalHistory { get; init; }
		public required string Allergies { get; init; }
		public required BloodType BloodType { get; init; }
	}
}
