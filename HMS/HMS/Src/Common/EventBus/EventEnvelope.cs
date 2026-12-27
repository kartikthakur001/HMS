using System.Text.Json;

namespace Common.EventBus
{
	/// <summary>
	/// An event as it travels: its id, its name (the routing key, which is the event's class name) and its JSON.
	/// The outbox stores envelopes and the bus moves them, so neither needs the event's .NET type.
	/// </summary>
	public sealed record EventEnvelope(Guid Id, string Name, string Payload)
	{
		/// <summary>One serializer for every event, on both the publishing and the handling side.</summary>
		public static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

		public static EventEnvelope From(IntegrationEvent integrationEvent)
		{
			ArgumentNullException.ThrowIfNull(integrationEvent);
			var type = integrationEvent.GetType();
			return new EventEnvelope(
				integrationEvent.Id,
				NameOf(type),
				JsonSerializer.Serialize(integrationEvent, type, SerializerOptions));
		}

		public static string NameOf(Type eventType) => eventType.Name;
	}
}
