using MediatR;
using DoctorMicroservice.Entities;
using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace DoctorMicroservice.Commands
{
    public class UpsertDoctorCommand : BaseCommand, IRequest<DoctorDto>
    {
        public string Name { get; init; }
        public string Specialization { get; init; }
        public string LicenseNumber { get; init; }
        public string ContactInfo { get; init; }
        public string HospitalAffiliation { get; init; }

        [JsonIgnore]
        public Specialization Specialization1
        {
            get
            {
                return Enum.TryParse<Specialization>(Specialization, true, out var value) ? value : default;
            }
        }

        public UpsertDoctorCommand(string name, string specialization, string licenseNumber, string contactInfo, string hospitalAffiliation)
        {
            this.Name = name;
            this.Specialization = specialization;
            this.LicenseNumber = licenseNumber;
            this.ContactInfo = contactInfo;
            this.HospitalAffiliation = hospitalAffiliation;
        }
    }

}
