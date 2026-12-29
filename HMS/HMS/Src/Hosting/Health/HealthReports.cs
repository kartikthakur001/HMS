using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hms.Hosting.Health
{
	/// <summary>
	/// Runs the health checks with a given tag at most once per <see cref="Lifetime"/> and shares the answer.
	/// The endpoints are anonymous, and each run spends the free tiers' Cosmos DB and Redis allowance. Called
	/// non-stop, they cost about 350,000 of the 500,000 free Redis commands a month instead of all of them.
	/// </summary>
	public sealed class HealthReports(HealthCheckService checks, TimeProvider clock) : IDisposable
	{
		public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

		private readonly SemaphoreSlim _oneAtATime = new(1, 1);
		private readonly Dictionary<string, (HealthReport Report, DateTimeOffset TakenAt)> _latest = [];

		public async Task<HealthReport> GetAsync(string tag, CancellationToken cancellationToken)
		{
			await _oneAtATime.WaitAsync(cancellationToken);
			try
			{
				if (_latest.TryGetValue(tag, out var last) && clock.GetUtcNow() - last.TakenAt < Lifetime)
				{
					return last.Report;
				}

				// Not the caller's token: a caller who hangs up must not leave the next one to start over.
				var report = await checks.CheckHealthAsync(check => check.Tags.Contains(tag), CancellationToken.None);
				_latest[tag] = (report, clock.GetUtcNow());
				return report;
			}
			finally
			{
				_oneAtATime.Release();
			}
		}

		public void Dispose() => _oneAtATime.Dispose();
	}
}
