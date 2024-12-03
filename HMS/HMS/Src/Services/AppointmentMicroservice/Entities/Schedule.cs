namespace AppointmentMicroservice.Entities
{
	public class Schedule
	{
		public string ScheduleID { get; set; }
		public string DoctorID { get; set; }
		public DayOfWeek DayOfWeek { get; set; }
		public TimeSpan StartTime { get; set; }
		public TimeSpan EndTime { get; set; }
		public bool IsAvailable { get; set; }
	}
}
