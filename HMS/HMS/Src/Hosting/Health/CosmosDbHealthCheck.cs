using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hms.Hosting.Health
{
	/// <summary>
	/// Runs one query for an id that never exists, so it proves sign-in, network and item reads without touching a
	/// record. One container is enough: all four are in one database, and DbStarterService checks each at startup.
	/// </summary>
	public sealed class CosmosDbHealthCheck(AuthenticationMicroservice.Entities.CosmosDbContext database) : IHealthCheck
	{
		public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
		{
			// Not AnyAsync: its EXISTS query with no FROM is refused by the Cosmos DB emulator.
			await database.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == Guid.Empty, cancellationToken);
			return HealthCheckResult.Healthy();
		}
	}
}
