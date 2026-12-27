using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Common.EventBus
{
	/// <summary>
	/// Fallback transport when no RabbitMQ connection string is configured: local development, tests and the free demo.
	/// Still asynchronous (the publisher never waits for handlers), but in-process only: one instance, no retry,
	/// and an event accepted here but not yet handled is lost if the process stops. The outbox has already
	/// marked it published by then, so use RabbitMQ wherever losing a notice matters.
	/// </summary>
	public sealed class InMemoryEventBus : IEventBus
	{
		// Bounded so a stuck handler applies back-pressure to the outbox instead of growing memory without limit.
		private readonly Channel<EventEnvelope> _channel = Channel.CreateBounded<EventEnvelope>(
			new BoundedChannelOptions(1_000) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

		internal ChannelReader<EventEnvelope> Reader => _channel.Reader;

		public Task PublishAsync(EventEnvelope envelope, CancellationToken cancellationToken) =>
			_channel.Writer.WriteAsync(envelope, cancellationToken).AsTask();
	}

	/// <summary>Delivers what <see cref="InMemoryEventBus"/> accepted, one event at a time.</summary>
	public sealed class InMemoryEventBusWorker(
		InMemoryEventBus bus,
		IntegrationEventDispatcher dispatcher,
		ILogger<InMemoryEventBusWorker> logger) : BackgroundService
	{
		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			try
			{
				await foreach (var envelope in bus.Reader.ReadAllAsync(stoppingToken))
				{
					try
					{
						await dispatcher.DispatchAsync(envelope, stoppingToken);
					}
					catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
					{
						logger.LogError(ex, "Handler failed for event {EventName} {EventId}; the in-memory bus does not retry.", envelope.Name, envelope.Id);
					}
				}
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				// Host shutdown.
			}
		}
	}
}
