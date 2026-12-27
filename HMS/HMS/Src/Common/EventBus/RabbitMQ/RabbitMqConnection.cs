using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Common.EventBus.RabbitMQ
{
	/// <summary>
	/// One TCP connection per process, opened on first use rather than at startup, so a broker that is down
	/// never stops the API from starting. The client's automatic recovery reopens it after a network drop.
	/// </summary>
	public sealed class RabbitMqConnection(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnection> logger) : IAsyncDisposable
	{
		private readonly SemaphoreSlim _gate = new(1, 1);
		private IConnection? _connection;

		public async Task<IConnection> GetAsync(CancellationToken cancellationToken)
		{
			if (_connection is { IsOpen: true } open)
			{
				return open;
			}

			await _gate.WaitAsync(cancellationToken);
			try
			{
				if (_connection is { IsOpen: true } reopened)
				{
					return reopened;
				}

				if (_connection is not null)
				{
					await _connection.DisposeAsync();
					_connection = null;
				}

				var factory = new ConnectionFactory
				{
					Uri = new Uri(options.Value.ConnectionString),
					AutomaticRecoveryEnabled = true,
					TopologyRecoveryEnabled = true,
					ClientProvidedName = "hms-" + options.Value.Queue,
				};
				_connection = await factory.CreateConnectionAsync(cancellationToken);
				// Log the host only: the URI carries the password.
				logger.LogInformation("Connected to RabbitMQ at {Host}.", factory.HostName);
				return _connection;
			}
			finally
			{
				_gate.Release();
			}
		}

		/// <summary>Declares the exchanges and queues this app uses. Safe to repeat: declarations are idempotent.</summary>
		public static async Task DeclareTopologyAsync(IChannel channel, RabbitMqOptions options, IEnumerable<string> eventNames, CancellationToken cancellationToken)
		{
			await channel.ExchangeDeclareAsync(options.Exchange, ExchangeType.Direct, durable: true, autoDelete: false, cancellationToken: cancellationToken);
			await channel.ExchangeDeclareAsync(options.DeadLetterExchange, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: cancellationToken);

			await channel.QueueDeclareAsync(options.DeadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
			await channel.QueueBindAsync(options.DeadLetterQueue, options.DeadLetterExchange, routingKey: "", cancellationToken: cancellationToken);

			// A message the handler rejects goes to the dead-letter queue for inspection instead of being lost or retried forever.
			var queueArguments = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = options.DeadLetterExchange };
			await channel.QueueDeclareAsync(options.Queue, durable: true, exclusive: false, autoDelete: false, arguments: queueArguments, cancellationToken: cancellationToken);

			foreach (var eventName in eventNames)
			{
				await channel.QueueBindAsync(options.Queue, options.Exchange, routingKey: eventName, cancellationToken: cancellationToken);
			}
		}

		public async ValueTask DisposeAsync()
		{
			if (_connection is not null)
			{
				await _connection.DisposeAsync();
			}
			_gate.Dispose();
		}
	}
}
