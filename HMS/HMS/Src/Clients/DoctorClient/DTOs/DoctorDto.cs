namespace DoctorClient.DTOs
{
	public class DoctorDto
	{
		public Guid DoctorID { get; init; }
		public string Name { get; init; } = string.Empty;
		public string Specialization { get; init; } = string.Empty;
		public string LicenseNumber { get; init; } = string.Empty;
		public string ContactInfo { get; init; } = string.Empty;
		public string HospitalAffiliation { get; init; } = string.Empty;
		public List<ScheduleDto> Schedules { get; init; } =[];
		public decimal? Fee20Minutes { get; init; }
		public decimal? Fee40Minutes { get; init; }
		public List<BlockedTimeDto> BlockedTimes { get; init; } = [];
	}
}