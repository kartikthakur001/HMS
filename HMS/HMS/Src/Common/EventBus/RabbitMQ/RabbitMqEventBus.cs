using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Common.EventBus.RabbitMQ
{
	/// <summary>
	/// Publishes with publisher confirms and mandatory routing: <see cref="PublishAsync"/> completes only after the broker
	/// has stored the message in at least one queue, and throws otherwise. The outbox keeps the event until then,
	/// so a broker outage delays notifications instead of losing them.
	/// </summary>
	public sealed class RabbitMqEventBus(
		RabbitMqConnection connection,
		IOptions<RabbitMqOptions> options,
		ILogger<RabbitMqEventBus> logger) : IEventBus, IAsyncDisposable
	{
		// One channel for publishing; channels aren't safe for concurrent publishes, so calls take turns.
		private readonly SemaphoreSlim _gate = new(1, 1);
		private IChannel? _channel;

		public async Task PublishAsync(EventEnvelope envelope, CancellationToken cancellationToken)
		{
			await _gate.WaitAsync(cancellationToken);
			try
			{
				var channel = await GetChannelAsync(cancellationToken);
				var properties = new BasicProperties
				{
					Persistent = true,
					MessageId = envelope.Id.ToString(),
					Type = envelope.Name,
					ContentType = "application/json",
				};

				await channel.BasicPublishAsync(
					exchange: options.Value.Exchange,
					routingKey: envelope.Name,
					mandatory: true,
					basicProperties: properties,
					body: Encoding.UTF8.GetBytes(envelope.Payload),
					cancellationToken: cancellationToken);

				logger.LogInformation("Published event {EventName} {EventId} to RabbitMQ.", envelope.Name, envelope.Id);
			}
			catch
			{
				// Start from a fresh channel next time; a failed confirm can leave this one closed.
				await ResetChannelAsync();
				throw;
			}
			finally
			{
				_gate.Release();
			}
		}

		private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
		{
			if (_channel is { IsOpen: true })
			{
				return _channel;
			}

			await ResetChannelAsync();
			var open = await connection.GetAsync(cancellationToken);
			_channel = await open.CreateChannelAsync(
				new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
				cancellationToken);
			await _channel.ExchangeDeclareAsync(options.Value.Exchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);
			return _channel;
		}

		private async Task ResetChannelAsync()
		{
			if (_channel is null)
			{
				return;
			}

			try
			{
				await _channel.DisposeAsync();
			}
			catch (Exception ex)
			{
				logger.LogDebug(ex, "Ignored an error while disposing a failed RabbitMQ channel.");
			}
			_channel = null;
		}

		public async ValueTask DisposeAsync()
		{
			await ResetChannelAsync();
			_gate.Dispose();
		}
	}
}
