using AppointmentMicroservice.Entities;
using Common.EventBus;
using Common.EventBus.Outbox;
using Microsoft.Extensions.Options;

namespace AppointmentMicroservice.Outbox
{
	/// <summary>Publishes events raised by appointments, such as AppointmentCancelled.</summary>
	public sealed class AppointmentOutboxDispatcher(
		IServiceScopeFactory scopeFactory,
		IEventBus eventBus,
		IOptions<OutboxOptions> options,
		ILogger<AppointmentOutboxDispatcher> logger)
		: OutboxDispatcher<CosmosDbContext, Appointment>(scopeFactory, eventBus, options, logger)
	{
		protected override IQueryable<Appointment> Pending(CosmosDbContext context) =>
			context.Appointments.Where(a => a.HasPendingEvents);
	}
}
