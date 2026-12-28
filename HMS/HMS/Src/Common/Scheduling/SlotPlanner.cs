namespace Common.Scheduling
{
	/// <summary>A stretch of one day. Used both for a doctor's working hours and for blocked time.</summary>
	public readonly record struct TimeRange(DateOnly Date, TimeOnly Start, TimeOnly End)
	{
		public static TimeRange WholeDay(DateOnly date) => new(date, TimeOnly.MinValue, TimeOnly.MaxValue);
	}

	/// <summary>The rules that turn a doctor's working hours into bookable visits. No storage, no clock.</summary>
	public static class SlotPlanner
	{
		public const int ShortVisitMinutes = 20;
		public const int LongVisitMinutes = 40;

		/// <summary>Assumed for appointments saved before visits had a length.</summary>
		public const int DefaultVisitMinutes = ShortVisitMinutes;

		/// <summary>Free time kept after every visit.</summary>
		public const int BufferMinutes = 5;

		/// <summary>A patient can't book a visit that starts sooner than this.</summary>
		public static readonly TimeSpan BookingCutoff = TimeSpan.FromHours(1);

		public static bool IsVisitLength(int minutes) => minutes is ShortVisitMinutes or LongVisitMinutes;

		/// <summary>
		/// Times a visit of this length can start, earliest first. Starts are a short visit plus its buffer apart,
		/// whatever the length asked for, so both lengths share one set of times. A visit that would run past the
		/// working range or into blocked time is left out.
		/// </summary>
		public static IReadOnlyList<DateTime> Starts(IEnumerable<TimeRange> working, IReadOnlyCollection<TimeRange> blocked, int visitMinutes)
		{
			var length = TimeSpan.FromMinutes(visitMinutes);
			var step = TimeSpan.FromMinutes(ShortVisitMinutes + BufferMinutes);
			var starts = new SortedSet<DateTime>();

			foreach (var range in working)
			{
				// TimeSpan, not TimeOnly: TimeOnly wraps round at midnight.
				for (var from = range.Start.ToTimeSpan(); from + length <= range.End.ToTimeSpan(); from += step)
				{
					var to = from + length;
					var isBlocked = blocked.Any(b => b.Date == range.Date && from < b.End.ToTimeSpan() && b.Start.ToTimeSpan() < to);
					if (!isBlocked)
					{
						starts.Add(range.Date.ToDateTime(TimeOnly.FromTimeSpan(from)));
					}
				}
			}

			return starts.ToList();
		}

		/// <summary>Whether two visits are closer together than the buffer allows.</summary>
		public static bool Clashes(DateTime first, int firstMinutes, DateTime second, int secondMinutes) =>
			first < second.AddMinutes(secondMinutes + BufferMinutes) && second < first.AddMinutes(firstMinutes + BufferMinutes);
	}

	/// <summary>Appointment times are stored as clinic wall-clock time with no zone. The clinic is in India.</summary>
	public static class ClinicClock
	{
		// India has no daylight saving, so a fixed offset is exact and needs no time zone database on the server.
		private static readonly TimeSpan IndiaOffset = new(5, 30, 0);

		public static DateTime Now(TimeProvider timeProvider) => timeProvider.GetUtcNow().ToOffset(IndiaOffset).DateTime;

		public static DateOnly Today(TimeProvider timeProvider) => DateOnly.FromDateTime(Now(timeProvider));
	}
}
