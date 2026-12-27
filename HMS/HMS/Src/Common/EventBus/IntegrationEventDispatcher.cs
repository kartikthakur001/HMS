using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Common.EventBus
{
	/// <summary>Which handler types react to which event name. Filled by <c>AddIntegrationEventHandler</c>.</summary>
	public sealed class EventSubscriptions
	{
		private readonly Dictionary<string, (Type EventType, List<Type> HandlerTypes)> _byName = new(StringComparer.Ordinal);

		public IReadOnlyCollection<string> EventNames => _byName.Keys;

		public void Add<TEvent, THandler>()
			where TEvent : IntegrationEvent
			where THandler : IIntegrationEventHandler<TEvent>
		{
			var name = EventEnvelope.NameOf(typeof(TEvent));
			if (!_byName.TryGetValue(name, out var entry))
			{
				entry = (typeof(TEvent), new List<Type>());
				_byName[name] = entry;
			}
			else if (entry.EventType != typeof(TEvent))
			{
				// The routing key is the class name, so two event classes with one name would be indistinguishable.
				throw new InvalidOperationException($"Two event types are named '{name}': {entry.EventType} and {typeof(TEvent)}.");
			}

			if (!entry.HandlerTypes.Contains(typeof(THandler)))
			{
				entry.HandlerTypes.Add(typeof(THandler));
			}
		}

		public bool TryGet(string eventName, out Type eventType, out IReadOnlyList<Type> handlerTypes)
		{
			if (_byName.TryGetValue(eventName, out var entry))
			{
				eventType = entry.EventType;
				handlerTypes = entry.HandlerTypes;
				return true;
			}

			eventType = typeof(void);
			handlerTypes = Array.Empty<Type>();
			return false;
		}
	}

	/// <summary>
	/// Runs the handlers for one received envelope. Shared by every transport so they all behave the same:
	/// each handler gets its own DI scope, and any exception reaches the transport, which decides on retry or dead-lettering.
	/// </summary>
	public sealed class IntegrationEventDispatcher(
		IServiceScopeFactory scopeFactory,
		IOptions<EventSubscriptions> subscriptions,
		ILogger<IntegrationEventDispatcher> logger)
	{
		public bool HasSubscribers(string eventName) => subscriptions.Value.TryGet(eventName, out _, out _);

		public async Task DispatchAsync(EventEnvelope envelope, CancellationToken cancellationToken)
		{
			if (!subscriptions.Value.TryGet(envelope.Name, out var eventType, out var handlerTypes))
			{
				logger.LogDebug("No handler for event {EventName} {EventId}; skipped.", envelope.Name, envelope.Id);
				return;
			}

			// A payload that doesn't parse will never parse: JsonException tells the transport not to retry.
			var integrationEvent = (IntegrationEvent?)JsonSerializer.Deserialize(envelope.Payload, eventType, EventEnvelope.SerializerOptions)
				?? throw new JsonException($"Event {envelope.Name} {envelope.Id} has an empty payload.");

			var handlerInterface = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);
			var handleMethod = handlerInterface.GetMethod(nameof(IIntegrationEventHandler<IntegrationEvent>.HandleAsync))!;

			foreach (var handlerType in handlerTypes)
			{
				await using var scope = scopeFactory.CreateAsyncScope();
				var handler = scope.ServiceProvider.GetRequiredService(handlerType);

				logger.LogInformation("Handling event {EventName} {EventId} with {Handler}.", envelope.Name, envelope.Id, handlerType.Name);
				Task handling;
				try
				{
					handling = (Task)handleMethod.Invoke(handler, [integrationEvent, cancellationToken])!;
				}
				catch (TargetInvocationException ex) when (ex.InnerException is not null)
				{
					// Surface the handler's own exception, not the reflection wrapper.
					ExceptionDispatchInfo.Throw(ex.InnerException);
					throw;
				}
				await handling;
			}
		}
	}
}
