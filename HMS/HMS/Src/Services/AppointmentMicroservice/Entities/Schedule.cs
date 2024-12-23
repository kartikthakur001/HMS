namespace AppointmentMicroservice.Entities
{
    // Represents a doctor's schedule
    public class Schedule
    {
        // Unique identifier for the schedule
        public string ScheduleID { get; set; } = string.Empty;

        // Unique identifier for the doctor
        public string DoctorID { get; set; } = string.Empty;

        // Day of the week for the schedule
        public DayOfWeek DayOfWeek { get; set; }

        // Start time of the schedule
        public TimeSpan StartTime { get; set; }

        // End time of the schedule
        public TimeSpan EndTime { get; set; }

        // Indicates whether the doctor is available during this schedule
        public bool IsAvailable { get; set; }
    }
}
