using System.Text.Json.Serialization;
using Common.Enums;
using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Commands
{
	public class UpsertPatientCommand : BaseCommand, IRequest<Guid>
	{
		public string Name { get; init; } = string.Empty;
		[JsonRequired]
		public DateOnly DateOfBirth { get; init; }
		public string Gender { get; init; } = string.Empty;
		public string ContactNumber { get; init; } = string.Empty;
		public string Email { get; init; } = string.Empty;
		public string Address { get; init; } = string.Empty;
		public string EmergencyContact { get; init; } = string.Empty;
		public string MedicalHistory { get; init; } = string.Empty;
		public string Allergies { get; init; } = string.Empty;
		public string BloodType { get; init; } = string.Empty;

		[JsonIgnore]
        public Gender GenderType
        {
            get
            {
                return Enum.TryParse<Gender>(Gender, true, out var value) ? value : default;
            }
        }

		[JsonIgnore]
        public BloodType BloodGroupType
		{
			get
			{
				return Enum.TryParse<BloodType>(BloodType, true, out var value) ? value : default;
			}
		}
	}
}
