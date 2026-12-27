namespace Common.EventBus.RabbitMQ
{
	/// <summary>
	/// Section "EventBus:RabbitMQ". Only <see cref="ConnectionString"/> is needed; on App Service set
	/// EventBus__RabbitMQ__ConnectionString to the broker's amqps:// URL. Leave it empty to use the in-memory bus.
	/// </summary>
	public sealed class RabbitMqOptions
	{
		public const string SectionName = "EventBus:RabbitMQ";

		/// <summary>amqp:// or amqps:// URI including credentials. A secret: keep it out of appsettings.json.</summary>
		public string ConnectionString { get; set; } = "";

		/// <summary>Direct exchange every service publishes to; the routing key is the event's class name.</summary>
		public string Exchange { get; set; } = "hms.events";

		/// <summary>This app's durable queue. Every instance of the same app shares it, so each event is handled once per app.</summary>
		public string Queue { get; set; } = "hms.mono";

		/// <summary>Deliveries in flight per consumer. Small, because handlers are I/O bound and the free broker plans are small.</summary>
		public ushort PrefetchCount { get; set; } = 10;

		public string DeadLetterExchange => Exchange + ".dlx";

		public string DeadLetterQueue => Queue + ".dead";

		public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
	}
}
