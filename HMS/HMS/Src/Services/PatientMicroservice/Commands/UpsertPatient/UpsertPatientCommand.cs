using Common.Enums;
using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Commands
{
	public class UpsertPatientCommand : BaseCommand, IRequest<PatientDto>
	{
		public string Name { get; init; } = string.Empty;
		public DateOnly DateOfBirth { get; init; }
		public Gender Gender { get; init; }
		public string ContactNumber { get; init; } = string.Empty;
		public string Email { get; init; } = string.Empty;
		public string Address { get; init; } = string.Empty;
		public string EmergencyContact { get; init; } = string.Empty;
		public string MedicalHistory { get; init; } = string.Empty;
		public string Allergies { get; init; } = string.Empty;
		public BloodType BloodType { get; init; }
	}
}
