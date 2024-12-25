using MediatR;
using DoctorMicroservice.Entities;
using Common.Enums;
using System.Text.Json.Serialization;

namespace DoctorMicroservice.Commands
{
    public class UpsertDoctorCommand : BaseCommand, IRequest<Guid>
    {
        public string Name { get; init; } = string.Empty;
        public string Specialization { get; init; } = string.Empty;
        public string LicenseNumber { get; init; } = string.Empty;
        public string ContactInfo { get; init; } = string.Empty;
        public string HospitalAffiliation { get; init; } = string.Empty;

        [JsonIgnore]
        public Specialization SpecializationType
        {
            get
            {
                return Enum.TryParse<Specialization>(Specialization, true, out var value) ? value : default;
            }
        }
    }
}
