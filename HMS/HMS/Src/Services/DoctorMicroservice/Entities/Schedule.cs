using Microsoft.Net.Http.Headers;

namespace DoctorMicroservice.Entities
{
	public record class Schedule
	{
		public Guid ScheduleID { get; set; }
		public DateOnly Date { get; private set; }
		public TimeOnly StartTime { get; private set; }
		public TimeOnly EndTime { get; private set; }
		public bool IsAvailable { get; private set; }

		private Schedule()
		{
		}

		public Schedule(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, bool IsAvailable)
		{
			this.Date = Date;
			this.StartTime = StartTime;
			this.EndTime = EndTime;
			this.IsAvailable = IsAvailable;
		}

		public void Update(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, bool IsAvailable)
		{
			this.Date = Date;
			this.StartTime = StartTime;
			this.EndTime = EndTime;
			this.IsAvailable = IsAvailable;
		}

		public void SetAvailability(bool IsAvailable)
		{
			this.IsAvailable = IsAvailable;
		}
	}
}
