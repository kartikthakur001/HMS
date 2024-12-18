using DoctorMicroservice.Entities;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DoctorMicroservice.Entities
{
	public class DoctorDto
	{
		public Guid DoctorID { get; set; }
		public string Name { get; init; } = string.Empty;
		public string Specialization  { get; init; } = string.Empty;
		public string LicenseNumber { get; init; }= string.Empty;
		public string ContactInfo { get; init; }= string.Empty;
		public string HospitalAffiliation { get; init; }= string.Empty;
		public ScheduleDto? Schedule { get; init; }
	}
}
