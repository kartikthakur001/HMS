using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Common.EventBus.Outbox
{
	/// <summary>Section "EventBus:Outbox".</summary>
	public sealed class OutboxOptions
	{
		public const string SectionName = "EventBus:Outbox";

		/// <summary>How often to look for unpublished events. Bounds the notification delay; each look is one cheap filtered query.</summary>
		public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);

		/// <summary>Documents read per look.</summary>
		public int BatchSize { get; set; } = 50;
	}

	/// <summary>
	/// Publishes events saved in aggregates' outboxes, then removes them from the document.
	/// Delivery is at least once: if the process stops between the broker's confirm and the save,
	/// the event is published again on the next look, which is why handlers must be idempotent.
	/// The document is saved with its ETag, so a concurrent edit makes the save fail and nothing is overwritten;
	/// the event then stays pending and is published again (a duplicate, never a loss).
	/// </summary>
	public abstract class OutboxDispatcher<TContext, TAggregate>(
		IServiceScopeFactory scopeFactory,
		IEventBus eventBus,
		IOptions<OutboxOptions> options,
		ILogger logger) : BackgroundService
		where TContext : DbContext
		where TAggregate : class, IHasOutbox
	{
		/// <summary>Tracked query for aggregates whose <c>HasPendingEvents</c> is true.</summary>
		protected abstract IQueryable<TAggregate> Pending(TContext context);

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			while (!stoppingToken.IsCancellationRequested)
			{
				try
				{
					await PublishPendingAsync(stoppingToken);
				}
				catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
				{
					return;
				}
				catch (Exception ex)
				{
					// Database or broker down: log and look again later. Nothing is lost; events stay in their documents.
					logger.LogError(ex, "Outbox pass failed for {Aggregate}; retrying in {Delay}.", typeof(TAggregate).Name, options.Value.PollInterval);
				}

				try
				{
					await Task.Delay(options.Value.PollInterval, stoppingToken);
				}
				catch (OperationCanceledException)
				{
					return;
				}
			}
		}

		/// <summary>One pass. Returns the number of events published.</summary>
		public async Task<int> PublishPendingAsync(CancellationToken cancellationToken)
		{
			await using var scope = scopeFactory.CreateAsyncScope();
			var context = scope.ServiceProvider.GetRequiredService<TContext>();

			var aggregates = await Pending(context).Take(options.Value.BatchSize).ToListAsync(cancellationToken);
			var published = 0;

			foreach (var aggregate in aggregates)
			{
				foreach (var pending in aggregate.PendingEvents.ToList())
				{
					// Throws if the broker refuses; the remaining events of this pass wait for the next one.
					await eventBus.PublishAsync(pending.ToEnvelope(), cancellationToken);
					aggregate.MarkPublished(pending.Id);
					published++;
				}

				try
				{
					await context.SaveChangesAsync(cancellationToken);
				}
				catch (DbUpdateConcurrencyException ex)
				{
					logger.LogWarning(ex, "{Aggregate} changed while its events were published; they will be published again.", typeof(TAggregate).Name);
					context.ChangeTracker.Clear();
					return published;
				}
			}

			return published;
		}
	}
}
