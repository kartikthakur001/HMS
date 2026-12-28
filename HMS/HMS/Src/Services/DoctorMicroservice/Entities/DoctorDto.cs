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
		public double? HospitalLatitude { get; init; }
		public double? HospitalLongitude { get; init; }
		public string? HospitalCity { get; init; }
		public string? HospitalPinCode { get; init; }
		public List<ScheduleDto> Schedules { get; init; } = new List<ScheduleDto>();
		public decimal? Fee20Minutes { get; init; }
		public decimal? Fee40Minutes { get; init; }
		public List<BlockedTimeDto> BlockedTimes { get; init; } = new List<BlockedTimeDto>();
	}
}
