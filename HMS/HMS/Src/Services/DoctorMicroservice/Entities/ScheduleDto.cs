using System.Globalization;

namespace DoctorMicroservice.Entities
{
    public class ScheduleDto 
    { 
        public int DayOfWeek { get; set; } 
        public string StartTime { get; set; } 
        public string EndTime { get; set; }
         public bool IsAvailable { get; set; }
         
    }
}