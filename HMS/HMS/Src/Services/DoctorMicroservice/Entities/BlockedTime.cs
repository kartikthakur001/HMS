using Common.Scheduling;

namespace DoctorMicroservice.Entities
{
	/// <summary>Time a doctor takes no visits. Both times empty means the whole day.</summary>
	public class BlockedTime
	{
		public Guid BlockedTimeID { get; set; }
		public DateOnly Date { get; set; }
		public TimeOnly? StartTime { get; set; }
		public TimeOnly? EndTime { get; set; }

		public TimeRange ToRange() => StartTime is TimeOnly start && EndTime is TimeOnly end
			? new TimeRange(Date, start, end)
			: TimeRange.WholeDay(Date);
	}
}
