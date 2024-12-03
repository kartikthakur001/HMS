using System.Globalization;

namespace DoctorMicroservice.Entities
{
	public record class Schedule
	{
		public DayOfWeek DayOfWeek { get; set; }
		public TimeOnly StartTime { get; set; }
		public TimeOnly EndTime { get; set; }
		public bool IsAvailable { get; set; }

		public Schedule(DayOfWeek DayOfWeek,TimeOnly StartTime,TimeOnly EndTime,bool IsAvailable)
		{
			this.DayOfWeek = DayOfWeek;
			this.StartTime = StartTime ;
			this.EndTime = EndTime;
			this.IsAvailable = IsAvailable;
		}

		public void Update(DayOfWeek DayOfWeek,TimeOnly StartTime,TimeOnly EndTime,bool IsAvailable)
		{
			this.DayOfWeek = DayOfWeek;
			this.StartTime = StartTime;
			this.EndTime = EndTime;
			this.IsAvailable = IsAvailable;	
		}

	}
}
