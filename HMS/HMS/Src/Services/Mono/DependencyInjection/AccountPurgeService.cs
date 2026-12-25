using AuthenticationMicroservice.Repository;

namespace Mono.DependencyInjection
{
	/// <summary>
	/// Runs the account purge at startup and then on a fixed interval. Settings:
	///   AccountRemoval:GraceDays            days a login stays disabled before it's purged (default 10, must be > 0)
	///   AccountRemoval:CheckIntervalHours   how often to look (default 24, must be > 0)
	/// Invalid values stop the app at startup rather than purging on a wrong schedule.
	/// </summary>
	public class AccountPurgeService : BackgroundService
	{
		public const int DefaultGraceDays = 10;
		public const int DefaultCheckIntervalHours = 24;

		private readonly IServiceProvider _serviceProvider;
		private readonly ILogger<AccountPurgeService> _logger;
		private readonly TimeSpan _gracePeriod;
		private readonly TimeSpan _checkInterval;

		public AccountPurgeService(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<AccountPurgeService> logger)
		{
			_serviceProvider = serviceProvider;
			_logger = logger;

			var graceDays = configuration.GetValue("AccountRemoval:GraceDays", DefaultGraceDays);
			var intervalHours = configuration.GetValue("AccountRemoval:CheckIntervalHours", DefaultCheckIntervalHours);

			if (graceDays <= 0)
			{
				throw new InvalidOperationException($"AccountRemoval:GraceDays must be greater than 0 (got {graceDays}).");
			}

			if (intervalHours <= 0)
			{
				throw new InvalidOperationException($"AccountRemoval:CheckIntervalHours must be greater than 0 (got {intervalHours}).");
			}

			_gracePeriod = TimeSpan.FromDays(graceDays);
			_checkInterval = TimeSpan.FromHours(intervalHours);
		}

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("Account purge: disabled logins are purged after {GracePeriod}; checking every {Interval}", _gracePeriod, _checkInterval);

			using var timer = new PeriodicTimer(_checkInterval);
			do
			{
				try
				{
					using var scope = _serviceProvider.CreateScope();
					var purger = scope.ServiceProvider.GetRequiredService<AccountPurger>();
					var purged = await purger.PurgeExpiredAsync(DateTime.UtcNow, _gracePeriod, stoppingToken);
					_logger.LogInformation("Account purge run finished: {Purged} login(s) purged", purged);
				}
				catch (Exception ex) when (ex is not OperationCanceledException)
				{
					// A failed run (for example Cosmos DB unreachable) is retried at the next interval.
					_logger.LogError(ex, "Account purge run failed");
				}
			}
			while (await timer.WaitForNextTickAsync(stoppingToken));
		}
	}
}
