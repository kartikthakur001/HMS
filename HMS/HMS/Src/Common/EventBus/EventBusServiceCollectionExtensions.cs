using Common.EventBus.Outbox;
using Common.EventBus.RabbitMQ;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Common.EventBus
{
	public enum EventBusTransport
	{
		InMemory,
		RabbitMQ,
	}

	public static class EventBusServiceCollectionExtensions
	{
		/// <summary>
		/// RabbitMQ when EventBus:RabbitMQ:ConnectionString is set, otherwise the in-process bus, so the app
		/// still starts with no broker. Returns the transport chosen, for the startup log.
		/// </summary>
		public static EventBusTransport AddEventBus(this IServiceCollection services, IConfiguration configuration)
		{
			services.AddOptions<EventSubscriptions>();
			services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
			services.AddSingleton<IntegrationEventDispatcher>();

			var rabbit = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();
			if (rabbit.IsConfigured)
			{
				if (!Uri.TryCreate(rabbit.ConnectionString, UriKind.Absolute, out var uri) || (uri.Scheme != "amqp" && uri.Scheme != "amqps"))
				{
					// Fail at startup with a clear message. The value is a secret, so it isn't echoed.
					throw new InvalidOperationException($"{RabbitMqOptions.SectionName}:ConnectionString must be an amqp:// or amqps:// URI.");
				}

				services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
				services.AddSingleton<RabbitMqConnection>();
				services.AddSingleton<IEventBus, RabbitMqEventBus>();
				services.AddHostedService<RabbitMqConsumer>();
				return EventBusTransport.RabbitMQ;
			}

			services.AddSingleton<InMemoryEventBus>();
			services.AddSingleton<IEventBus>(provider => provider.GetRequiredService<InMemoryEventBus>());
			services.AddHostedService<InMemoryEventBusWorker>();
			return EventBusTransport.InMemory;
		}

		public static IServiceCollection AddIntegrationEventHandler<TEvent, THandler>(this IServiceCollection services)
			where TEvent : IntegrationEvent
			where THandler : class, IIntegrationEventHandler<TEvent>
		{
			services.AddScoped<THandler>();
			services.Configure<EventSubscriptions>(subscriptions => subscriptions.Add<TEvent, THandler>());
			return services;
		}

		/// <summary>Registers an outbox dispatcher as a hosted service, and as itself so tests can run one pass.</summary>
		public static IServiceCollection AddOutboxDispatcher<TDispatcher>(this IServiceCollection services)
			where TDispatcher : class, IHostedService
		{
			services.AddSingleton<TDispatcher>();
			services.AddHostedService(provider => provider.GetRequiredService<TDispatcher>());
			return services;
		}
	}
}
