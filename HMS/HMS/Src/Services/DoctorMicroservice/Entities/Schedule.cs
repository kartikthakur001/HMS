using System.Text.Json.Serialization;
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

		/// <summary>The appointment that last took this slot. See <see cref="Common.Scheduling.ISlotReservations"/>.</summary>
		[JsonInclude] // The repository's Redis cache round-trips this class with System.Text.Json.
		public Guid? HeldByAppointmentId { get; private set; }

		[JsonInclude]
		public DateTime? HeldSinceUtc { get; private set; }

		public void Hold(Guid appointmentId, DateTime nowUtc)
		{
			HeldByAppointmentId = appointmentId;
			HeldSinceUtc = nowUtc;
		}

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
