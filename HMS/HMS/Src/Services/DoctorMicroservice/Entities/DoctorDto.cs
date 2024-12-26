namespace DoctorMicroservice.Entities
{
	public class DoctorDto
	{
		public Guid DoctorID { get; init; }
		public string Name { get; init; } = string.Empty;
		public string Specialization { get; init; } = string.Empty;
		public string LicenseNumber { get; init; } = string.Empty;
		public string ContactInfo { get; init; } = string.Empty;
		public string HospitalAffiliation { get; init; } = string.Empty;
		public List<ScheduleDto> Schedules { get; init; } = new List<ScheduleDto>();
	}
}
