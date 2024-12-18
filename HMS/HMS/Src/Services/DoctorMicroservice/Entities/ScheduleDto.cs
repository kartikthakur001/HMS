using System.Text.Json.Serialization;

namespace DoctorMicroservice.Entities
{
    public class ScheduleDto 
    {
        public string DayOfWeek { get; init; } = string.Empty;
        public TimeOnly StartTime { get; init; } 
        public TimeOnly EndTime { get; init; }
        public bool IsAvailable { get; init; }
         
    }
}