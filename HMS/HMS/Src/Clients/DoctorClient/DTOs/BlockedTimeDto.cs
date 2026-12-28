using Common.Scheduling;

namespace DoctorClient.DTOs
{
	public class BlockedTimeDto
	{
		public DateOnly Date { get; init; }
		public TimeOnly? StartTime { get; init; }
		public TimeOnly? EndTime { get; init; }

		/// <summary>Both times empty means the whole day.</summary>
		public TimeRange ToRange() => StartTime is TimeOnly start && EndTime is TimeOnly end
			? new TimeRange(Date, start, end)
			: TimeRange.WholeDay(Date);
	}
}
