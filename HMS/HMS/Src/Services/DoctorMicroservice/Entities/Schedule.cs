using Microsoft.Net.Http.Headers;

namespace DoctorMicroservice.Entities
{
	public record class Schedule
	{
		public Guid ScheduleID { get; set; }
		public DayOfWeek DayOfWeek { get; private set; }
		public TimeOnly StartTime { get; private set; }
		public TimeOnly EndTime { get; private set; }
		public bool IsAvailable { get; private set; }

		private Schedule()
		{
		}

		public Schedule(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsAvailable)
		{
			this.DayOfWeek = DayOfWeek;
			this.StartTime = StartTime;
			this.EndTime = EndTime;
			this.IsAvailable = IsAvailable;
		}

		public void Update(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsAvailable)
		{
			this.DayOfWeek = DayOfWeek;
			this.StartTime = StartTime;
			this.EndTime = EndTime;
			this.IsAvailable = IsAvailable;
		}
	}
}
