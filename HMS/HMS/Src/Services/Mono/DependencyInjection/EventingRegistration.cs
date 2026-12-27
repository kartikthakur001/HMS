using AppointmentMicroservice.Outbox;
using Common.EventBus;
using Common.IntegrationEvents;
using Common.Notifications;
using DoctorMicroservice.IntegrationEvents;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PatientMicroservice.IntegrationEvents;

namespace Mono.DependencyInjection
{
	/// <summary>
	/// Asynchronous messaging between the services hosted in Mono, and live notifications.
	/// Kept apart from ServiceRegistrationExtensions so the event wiring reads in one place.
	/// </summary>
	public static class EventingRegistration
	{
		public static EventBusTransport AddHmsEventing(this IServiceCollection services, IConfiguration configuration)
		{
			services.TryAddSingleton(TimeProvider.System);

			var transport = services.AddEventBus(configuration);

			// Publishers: aggregates that keep an outbox.
			services.AddOutboxDispatcher<AppointmentOutboxDispatcher>();

			// Subscribers: each service reacts in its own handler, as it would in a separate process.
			services.AddIntegrationEventHandler<AppointmentCancelledIntegrationEvent, AppointmentCancelledByDoctorHandler>();
			services.AddIntegrationEventHandler<AppointmentCancelledIntegrationEvent, AppointmentCancelledByPatientHandler>();

			services.AddSignalR();
			services.AddSingleton<INotificationSender, SignalRNotificationSender>();

			return transport;
		}
	}
}
