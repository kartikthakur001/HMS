using System.Text.Json;
using Common.EventBus;
using Common.EventBus.RabbitMQ;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventingTests
{
	public sealed record SomethingHappened : IntegrationEvent
	{
		public string What { get; init; } = "";
	}

	public sealed class RecordingHandler : IIntegrationEventHandler<SomethingHappened>
	{
		internal static readonly List<SomethingHappened> Received = new();
		public static TaskCompletionSource Delivered = new(TaskCreationOptions.RunContinuationsAsynchronously);

		public Task HandleAsync(SomethingHappened integrationEvent, CancellationToken cancellationToken)
		{
			lock (Received)
			{
				Received.Add(integrationEvent);
			}
			Delivered.TrySetResult();
			return Task.CompletedTask;
		}
	}

	public sealed class FailingHandler : IIntegrationEventHandler<SomethingHappened>
	{
		public Task HandleAsync(SomethingHappened integrationEvent, CancellationToken cancellationToken) =>
			throw new InvalidOperationException("handler broke");
	}

	[Collection(nameof(RecordingHandler))]
	public class EventBusTests
	{
		private static IConfiguration Config(string? rabbitConnectionString = null) =>
			new ConfigurationBuilder()
				.AddInMemoryCollection(new Dictionary<string, string?> { ["EventBus:RabbitMQ:ConnectionString"] = rabbitConnectionString })
				.Build();

		private static ServiceProvider Build(Action<IServiceCollection> register, string? rabbit = null)
		{
			var services = new ServiceCollection();
			services.AddLogging();
			services.AddEventBus(Config(rabbit));
			register(services);
			return services.BuildServiceProvider();
		}

		[Fact]
		public void Envelope_NameIsTheClassName_AndPayloadRoundTrips()
		{
			var happened = new SomethingHappened { What = "x" };

			var envelope = EventEnvelope.From(happened);

			Assert.Equal(happened.Id, envelope.Id);
			Assert.Equal("SomethingHappened", envelope.Name);
			Assert.Equal(happened, JsonSerializer.Deserialize<SomethingHappened>(envelope.Payload, EventEnvelope.SerializerOptions));
		}

		[Fact]
		public async Task Dispatcher_RunsEveryHandlerForTheEvent_AndSkipsUnknownEvents()
		{
			RecordingHandler.Received.Clear();
			await using var provider = Build(s => s.AddIntegrationEventHandler<SomethingHappened, RecordingHandler>());
			var dispatcher = provider.GetRequiredService<IntegrationEventDispatcher>();

			await dispatcher.DispatchAsync(EventEnvelope.From(new SomethingHappened { What = "booked" }), default);
			await dispatcher.DispatchAsync(new EventEnvelope(Guid.NewGuid(), "NobodyListens", "{}"), default);

			Assert.Equal("booked", Assert.Single(RecordingHandler.Received).What);
			Assert.False(dispatcher.HasSubscribers("NobodyListens"));
		}

		[Fact]
		public async Task Dispatcher_SurfacesTheHandlersOwnException_AndRejectsBadPayloads()
		{
			await using var provider = Build(s => s.AddIntegrationEventHandler<SomethingHappened, FailingHandler>());
			var dispatcher = provider.GetRequiredService<IntegrationEventDispatcher>();

			var broke = await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.DispatchAsync(EventEnvelope.From(new SomethingHappened()), default));
			Assert.Equal("handler broke", broke.Message);

			// The RabbitMQ consumer dead-letters a JsonException straight away instead of retrying it.
			await Assert.ThrowsAnyAsync<JsonException>(() => dispatcher.DispatchAsync(new EventEnvelope(Guid.NewGuid(), "SomethingHappened", "not json"), default));
		}

		[Fact]
		public void TwoEventClassesWithOneName_AreRefusedAtRegistration()
		{
			var subscriptions = new EventSubscriptions();
			subscriptions.Add<SomethingHappened, RecordingHandler>();

			Assert.Throws<InvalidOperationException>(() => subscriptions.Add<Other.SomethingHappened, Other.Handler>());
		}

		[Fact]
		public async Task NoConnectionString_UsesTheInMemoryBus_WhichDeliversAsynchronously()
		{
			RecordingHandler.Received.Clear();
			RecordingHandler.Delivered = new(TaskCreationOptions.RunContinuationsAsynchronously);
			await using var provider = Build(s => s.AddIntegrationEventHandler<SomethingHappened, RecordingHandler>());
			Assert.IsType<InMemoryEventBus>(provider.GetRequiredService<IEventBus>());

			var worker = provider.GetServices<IHostedService>().OfType<InMemoryEventBusWorker>().Single();
			await worker.StartAsync(default);
			try
			{
				await provider.GetRequiredService<IEventBus>().PublishAsync(EventEnvelope.From(new SomethingHappened { What = "live" }), default);
				await RecordingHandler.Delivered.Task.WaitAsync(TimeSpan.FromSeconds(5));
			}
			finally
			{
				await worker.StopAsync(default);
			}

			Assert.Equal("live", Assert.Single(RecordingHandler.Received).What);
		}

		[Fact]
		public async Task ConnectionString_SelectsRabbitMQ_WithoutConnectingAtStartup()
		{
			var services = new ServiceCollection();
			services.AddLogging();

			var transport = services.AddEventBus(Config("amqps://user:secret@broker.invalid/vhost"));
			await using var provider = services.BuildServiceProvider();

			Assert.Equal(EventBusTransport.RabbitMQ, transport);
			// Resolving must not open a connection: the broker host above doesn't exist.
			Assert.IsType<RabbitMqEventBus>(provider.GetRequiredService<IEventBus>());
			Assert.Contains(provider.GetServices<IHostedService>(), s => s is RabbitMqConsumer);
		}

		[Theory]
		[InlineData("localhost:5672")]
		[InlineData("http://broker")]
		public void ConnectionString_ThatIsntAnAmqpUri_FailsAtStartupWithoutEchoingIt(string value)
		{
			var error = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddEventBus(Config(value)));

			Assert.DoesNotContain(value, error.Message);
		}

		[Fact]
		public void RabbitOptions_DeriveDeadLetterNames()
		{
			var options = new RabbitMqOptions();

			Assert.Equal("hms.events.dlx", options.DeadLetterExchange);
			Assert.Equal("hms.mono.dead", options.DeadLetterQueue);
			Assert.False(options.IsConfigured);
		}
	}
}

namespace EventingTests.Other
{
	public sealed record SomethingHappened : IntegrationEvent;

	public sealed class Handler : IIntegrationEventHandler<SomethingHappened>
	{
		public Task HandleAsync(SomethingHappened integrationEvent, CancellationToken cancellationToken) => Task.CompletedTask;
	}
}
