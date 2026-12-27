using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Common.EventBus.RabbitMQ
{
	/// <summary>
	/// Consumes this app's queue and hands each message to <see cref="IntegrationEventDispatcher"/>.
	/// Ack after the handlers succeed; on failure the message is redelivered once, then dead-lettered.
	/// If the broker can't be reached it keeps retrying with backoff (up to 1 minute) without stopping the host.
	/// </summary>
	public sealed class RabbitMqConsumer(
		RabbitMqConnection connection,
		IntegrationEventDispatcher dispatcher,
		IOptions<RabbitMqOptions> options,
		IOptions<EventSubscriptions> subscriptions,
		ILogger<RabbitMqConsumer> logger) : BackgroundService
	{
		private static readonly TimeSpan MaxBackoff = TimeSpan.FromMinutes(1);

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			if (subscriptions.Value.EventNames.Count == 0)
			{
				logger.LogInformation("No integration event handlers registered; RabbitMQ consumer not started.");
				return;
			}

			var backoff = TimeSpan.FromSeconds(2);
			while (!stoppingToken.IsCancellationRequested)
			{
				try
				{
					await ConsumeUntilChannelClosesAsync(stoppingToken);
					backoff = TimeSpan.FromSeconds(2);
				}
				catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
				{
					return;
				}
				catch (Exception ex)
				{
					logger.LogWarning(ex, "RabbitMQ consumer stopped; retrying in {Delay}.", backoff);
				}

				try
				{
					await Task.Delay(backoff, stoppingToken);
				}
				catch (OperationCanceledException)
				{
					return;
				}
				backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
			}
		}

		private async Task ConsumeUntilChannelClosesAsync(CancellationToken stoppingToken)
		{
			var settings = options.Value;
			var open = await connection.GetAsync(stoppingToken);
			await using var channel = await open.CreateChannelAsync(cancellationToken: stoppingToken);

			await RabbitMqConnection.DeclareTopologyAsync(channel, settings, subscriptions.Value.EventNames, stoppingToken);
			await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: settings.PrefetchCount, global: false, stoppingToken);

			var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			channel.ChannelShutdownAsync += (_, _) =>
			{
				closed.TrySetResult();
				return Task.CompletedTask;
			};

			var consumer = new AsyncEventingBasicConsumer(channel);
			consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(channel, delivery, stoppingToken);
			await channel.BasicConsumeAsync(settings.Queue, autoAck: false, consumer, stoppingToken);

			logger.LogInformation("Consuming RabbitMQ queue {Queue} for {Events}.", settings.Queue, string.Join(", ", subscriptions.Value.EventNames));
			await closed.Task.WaitAsync(stoppingToken);
		}

		private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken stoppingToken)
		{
			var name = delivery.RoutingKey;
			Guid.TryParse(delivery.BasicProperties.MessageId, out var id);
			var envelope = new EventEnvelope(id, name, Encoding.UTF8.GetString(delivery.Body.Span));

			try
			{
				await dispatcher.DispatchAsync(envelope, stoppingToken);
				await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				// Not acked: the broker redelivers it to the next consumer after shutdown.
			}
			catch (Exception ex)
			{
				// A malformed payload never succeeds, so it goes straight to the dead-letter queue.
				// Any other failure is retried once (redelivered), then dead-lettered.
				var requeue = ex is not JsonException && !delivery.Redelivered;
				logger.LogError(ex, "Handling event {EventName} {EventId} failed; {Outcome}.", name, id, requeue ? "redelivering once" : "dead-lettered");
				await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: requeue, stoppingToken);
			}
		}
	}
}
