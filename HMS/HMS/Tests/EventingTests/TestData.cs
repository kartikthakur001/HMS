using AppointmentMicroservice.Entities;
using Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventingTests
{
	internal static class TestData
	{
		public static readonly DateTime Now = new(2026, 12, 27, 9, 0, 0, DateTimeKind.Utc);

		public static Appointment Booked(Status status = Status.Booked) =>
			new(Guid.NewGuid(), "Asha Patel", Guid.NewGuid(), "Mehta", "Follow-up", new DateTime(2027, 1, 5, 10, 30, 0, DateTimeKind.Utc), status)
			{
				AppointmentID = Guid.NewGuid(),
			};

		/// <summary>A fresh in-memory database per test. Each call returns a new context on the same database.</summary>
		public static Func<CosmosDbContext> NewDatabase()
		{
			var options = new DbContextOptionsBuilder<CosmosDbContext>()
				.UseInMemoryDatabase("appointments-" + Guid.NewGuid())
				.Options;
			return () => new CosmosDbContext(options);
		}

		public static async Task<Appointment> SaveAsync(Func<CosmosDbContext> database, Appointment appointment)
		{
			await using var context = database();
			context.Entry(appointment).Property("CreatedAt").CurrentValue = Now;
			context.Appointments.Add(appointment);
			await context.SaveChangesAsync();
			return appointment;
		}
	}
}

namespace EventingTests
{
	internal sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
	{
		public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
	}
}
