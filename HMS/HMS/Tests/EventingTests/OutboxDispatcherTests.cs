using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Outbox;
using Common.EventBus;
using Common.EventBus.Outbox;
using Common.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EventingTests
{
	public class OutboxDispatcherTests
	{
		private sealed class FakeBus : IEventBus
		{
			public readonly List<EventEnvelope> Published = new();
			public bool Down { get; set; }

			public Task PublishAsync(EventEnvelope envelope, CancellationToken cancellationToken)
			{
				if (Down)
				{
					throw new IOException("broker unreachable");
				}
				Published.Add(envelope);
				return Task.CompletedTask;
			}
		}

		private readonly string _databaseName = "outbox-" + Guid.NewGuid();
		private readonly FakeBus _bus = new();
		private readonly ServiceProvider _provider;

		public OutboxDispatcherTests()
		{
			var services = new ServiceCollection();
			services.AddDbContext<CosmosDbContext>(options => options.UseInMemoryDatabase(_databaseName));
			_provider = services.BuildServiceProvider();
		}

		private AppointmentOutboxDispatcher Dispatcher() => new(
			_provider.GetRequiredService<IServiceScopeFactory>(),
			_bus,
			Options.Create(new OutboxOptions()),
			NullLogger<AppointmentOutboxDispatcher>.Instance);

		private async Task<Appointment> SaveCancelledAsync()
		{
			var appointment = TestData.Booked();
			appointment.Cancel(CancelledBy.Doctor, null, TestData.Now);
			await using var scope = _provider.CreateAsyncScope();
			var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
			context.Entry(appointment).Property("CreatedAt").CurrentValue = TestData.Now;
			context.Add(appointment);
			await context.SaveChangesAsync();
			return appointment;
		}

		private async Task<Appointment> ReloadAsync(Guid id)
		{
			await using var scope = _provider.CreateAsyncScope();
			return await scope.ServiceProvider.GetRequiredService<CosmosDbContext>().Appointments.SingleAsync(a => a.AppointmentID == id);
		}

		[Fact]
		public async Task PendingEvent_IsPublished_ThenRemovedFromTheDocument()
		{
			var appointment = await SaveCancelledAsync();
			var eventId = appointment.PendingEvents[0].Id;

			Assert.Equal(1, await Dispatcher().PublishPendingAsync(default));

			var published = Assert.Single(_bus.Published);
			Assert.Equal(eventId, published.Id);
			Assert.Equal(nameof(AppointmentCancelledIntegrationEvent), published.Name);
			Assert.False((await ReloadAsync(appointment.AppointmentID)).HasPendingEvents);

			// Nothing left: a second pass publishes nothing.
			Assert.Equal(0, await Dispatcher().PublishPendingAsync(default));
			Assert.Single(_bus.Published);
		}

		[Fact]
		public async Task BrokerDown_EventStaysInTheDocument_AndIsPublishedOnceItsBack()
		{
			var appointment = await SaveCancelledAsync();
			_bus.Down = true;

			await Assert.ThrowsAsync<IOException>(() => Dispatcher().PublishPendingAsync(default));
			Assert.True((await ReloadAsync(appointment.AppointmentID)).HasPendingEvents);

			_bus.Down = false;
			Assert.Equal(1, await Dispatcher().PublishPendingAsync(default));
			Assert.False((await ReloadAsync(appointment.AppointmentID)).HasPendingEvents);
		}

		[Fact]
		public async Task AppointmentsWithoutEvents_AreNotRead()
		{
			await using (var scope = _provider.CreateAsyncScope())
			{
				var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
				var plain = TestData.Booked();
				context.Entry(plain).Property("CreatedAt").CurrentValue = TestData.Now;
				context.Add(plain);
				await context.SaveChangesAsync();
			}

			Assert.Equal(0, await Dispatcher().PublishPendingAsync(default));
			Assert.Empty(_bus.Published);
		}
	}
}
