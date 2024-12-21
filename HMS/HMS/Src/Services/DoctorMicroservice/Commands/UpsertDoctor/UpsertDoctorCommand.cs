using MediatR;
using DoctorMicroservice.Entities;
using Common.Enums;

namespace DoctorMicroservice.Commands
{
    public class UpsertDoctorCommand : BaseCommand, IRequest<DoctorDto>
    {
        public string Name { get; init; } = string.Empty;
        public Specialization Specialization { get; init; }
        public string LicenseNumber { get; init; }= string.Empty;
        public string ContactInfo { get; init; }= string.Empty;
        public string HospitalAffiliation { get; init; }= string.Empty;
    }
}
