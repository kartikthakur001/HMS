namespace DoctorClient.DTOs
{
    public class ScheduleDto
    {
        public int DayOfWeek { get; init; }
        public TimeOnly StartTime { get; init; }
        public TimeOnly EndTime { get; init; }
        public bool IsAvailable { get; init; }
    }
}