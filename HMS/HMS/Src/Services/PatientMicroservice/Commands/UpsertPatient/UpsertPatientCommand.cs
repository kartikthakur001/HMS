using System.Text.Json.Serialization;
using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Commands
{
	public class UpsertPatientCommand : BaseCommand, IRequest<PatientDto>
	{
		public string Name { get; init; }
		public DateOnly DateOfBirth { get; init; }
		public Gender Gender { get; init; }
		public string ContactNumber { get; init; }
		public string Email { get; init; }
		public string Address { get; init; }
		public string EmergencyContact { get; init; }
		public string MedicalHistory { get; init; }
		public string Allergies { get; init; }
		public BloodType BloodType { get; init; }
	}
}
