using System.Globalization;

namespace DoctorMicroservice.Entities
{
    public class ScheduleDto 
    { 
        public int DayOfWeek { get; set; } 
        public TimeOnly StartTime { get; set; } 
        public TimeOnly EndTime { get; set; }
         public bool IsAvailable { get; set; }
         
    }
}