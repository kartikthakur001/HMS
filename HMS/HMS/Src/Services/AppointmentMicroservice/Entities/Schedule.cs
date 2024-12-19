namespace AppointmentMicroservice.Entities
{
	public class Schedule
	{
		public string ScheduleID { get; set; } = string.Empty;
		public string DoctorID { get; set; } = string.Empty;
		public DayOfWeek DayOfWeek { get; set; }
		public TimeSpan StartTime { get; set; }
		public TimeSpan EndTime { get; set; }
		public bool IsAvailable { get; set; }
	}
}
