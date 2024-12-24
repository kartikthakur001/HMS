namespace DoctorMicroservice.Entities
{
    public class ScheduleDto
    {
        public Guid ScheduleID { get; init; }
        public DateOnly Date { get; init; } 
        public TimeOnly StartTime { get; init; }
        public TimeOnly EndTime { get; init; }
        public bool IsAvailable { get; init; }
    }
}