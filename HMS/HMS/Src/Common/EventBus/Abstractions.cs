namespace Common.EventBus
{
	/// <summary>
	/// Moves an event to every subscriber. Callers that change data should not call this directly: raise the event
	/// on the aggregate so it is saved in the same document (the outbox), and the outbox dispatcher publishes it.
	/// </summary>
	public interface IEventBus
	{
		/// <summary>Completes once the transport has accepted the event (for RabbitMQ, once the broker confirmed it).</summary>
		Task PublishAsync(EventEnvelope envelope, CancellationToken cancellationToken);
	}

	/// <summary>Reacts to one event type. Registered with <c>AddIntegrationEventHandler</c>; resolved in its own DI scope.</summary>
	public interface IIntegrationEventHandler<in TEvent> where TEvent : IntegrationEvent
	{
		Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
	}
}
