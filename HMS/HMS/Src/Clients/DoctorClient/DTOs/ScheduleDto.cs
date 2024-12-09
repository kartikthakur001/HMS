using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoctorClient.DTOs
{
    public class ScheduleDto
    {
        public int DayOfWeek { get; set; } 
        public string StartTime { get; set; } 
        public string EndTime { get; set; }
        public bool IsAvailable { get; set; }
    }
}