using Common.Scheduling;

namespace EventingTests
{
	public class SlotPlannerTests
	{
		private static readonly DateOnly Day = new(2027, 1, 5);

		private static TimeRange Hours(int fromHour, int fromMinute, int toHour, int toMinute) =>
			new(Day, new TimeOnly(fromHour, fromMinute), new TimeOnly(toHour, toMinute));

		private static string[] Starts(int minutes, TimeRange working, params TimeRange[] blocked) =>
			SlotPlanner.Starts([working], blocked, minutes).Select(start => start.ToString("HH:mm")).ToArray();

		[Fact]
		public void BothLengthsShareStartTimes_TwentyFiveMinutesApart()
		{
			Assert.Equal(new[] { "10:00", "10:25", "10:50" }, Starts(20, Hours(10, 0, 11, 10)));
			Assert.Equal(new[] { "10:00", "10:25" }, Starts(40, Hours(10, 0, 11, 10)));
		}

		[Fact]
		public void BlockedTimeRemovesEveryVisitThatRunsIntoIt()
		{
			Assert.Equal(new[] { "10:00", "11:15" }, Starts(20, Hours(10, 0, 11, 40), Hours(10, 30, 11, 0)));
			Assert.Empty(Starts(20, Hours(10, 0, 11, 40), TimeRange.WholeDay(Day)));
		}

		[Fact]
		public void WorkingHoursEndingAtMidnightDoNotWrapRound()
		{
			Assert.Equal(new[] { "23:00", "23:25" }, Starts(20, Hours(23, 0, 23, 59)));
		}

		[Fact]
		public void TheClinicClockIsIndiaTime()
		{
			var now = ClinicClock.Now(new FixedTimeProvider(new DateTime(2027, 1, 4, 20, 0, 0, DateTimeKind.Utc)));

			Assert.Equal(new DateTime(2027, 1, 5, 1, 30, 0), now);
		}
	}
}
