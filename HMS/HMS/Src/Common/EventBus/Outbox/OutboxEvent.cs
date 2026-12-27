namespace Common.EventBus.Outbox
{
	/// <summary>
	/// An event waiting to be published, stored inside the document of the aggregate that raised it.
	/// Cosmos DB writes one document atomically, so the state change and its event are saved together or not at all.
	/// (EF Core 10's Cosmos provider has no multi-document transactions; transactional batches arrive in EF Core 11.)
	/// </summary>
	public sealed class OutboxEvent
	{
		private OutboxEvent() { }

		public OutboxEvent(EventEnvelope envelope)
		{
			Id = envelope.Id;
			Name = envelope.Name;
			Payload = envelope.Payload;
		}

		public Guid Id { get; private set; }

		public string Name { get; private set; } = "";

		public string Payload { get; private set; } = "";

		public EventEnvelope ToEnvelope() => new(Id, Name, Payload);
	}

	/// <summary>An aggregate that carries its own outbox. Raise events through it; the dispatcher clears them once published.</summary>
	public interface IHasOutbox
	{
		IReadOnlyList<OutboxEvent> PendingEvents { get; }

		/// <summary>True while <see cref="PendingEvents"/> is not empty. Stored, so the dispatcher can find documents with a plain filter.</summary>
		bool HasPendingEvents { get; }

		void MarkPublished(Guid eventId);
	}
}
