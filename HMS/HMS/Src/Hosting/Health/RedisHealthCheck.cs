using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hms.Hosting.Health
{
	/// <summary>
	/// Reads one key through the client the app uses. Redis is a hard dependency: the repositories read it before
	/// the database and don't catch its errors, so without it the patient, doctor and appointment reads all fail.
	/// </summary>
	public sealed class RedisHealthCheck(IDistributedCache cache) : IHealthCheck
	{
		private const string AbsentKey = "health:probe";

		public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
		{
			// WaitAsync, because the Redis client doesn't stop a command in flight when the token is cancelled.
			await cache.GetAsync(AbsentKey, cancellationToken).WaitAsync(cancellationToken);
			return HealthCheckResult.Healthy();
		}
	}
}
