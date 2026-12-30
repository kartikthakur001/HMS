using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hms.Hosting.Health
{
	/// <summary>
	/// Three anonymous endpoints. The answers name each check and its status only; errors go to the log.
	/// <list type="bullet">
	/// <item><c>/health/live</c>: the process answers. Calls no dependency, so an outage can't make a host restart the app.</item>
	/// <item><c>/health/ready</c>: Cosmos DB and Redis answer too. 503 when one doesn't.</item>
	/// <item><c>/health/deploy</c>: ready, plus checks for faults in the build itself. For the deploy workflow, not for a
	/// load balancer: a bad build would take every instance out at once.</item>
	/// </list>
	/// </summary>
	public static class HealthEndpoints
	{
		private const string Ready = "ready";
		private const string Deploy = "deploy";

		// Longer than a slow cold call, shorter than any caller's own timeout.
		private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(10);

		/// <summary>The commit this build came from, or "unknown". The .NET SDK appends it as "1.0.0+commit".</summary>
		public static string BuildCommit { get; } =
			typeof(HealthEndpoints).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
				.InformationalVersion.Split('+').ElementAtOrDefault(1) ?? "unknown";

		public static IServiceCollection AddHmsHealthChecks(this IServiceCollection services)
		{
			services.AddSingleton<HealthReports>();
			services.AddHealthChecks()
				.AddCheck<CosmosDbHealthCheck>("cosmos-db", tags: [Ready, Deploy], timeout: CheckTimeout)
				.AddCheck<RedisHealthCheck>("redis", tags: [Ready, Deploy], timeout: CheckTimeout);
			return services;
		}

		/// <summary>For the combined host, the only one with all three repositories.</summary>
		public static IServiceCollection AddCachedRecordsCheck(this IServiceCollection services)
		{
			services.AddHealthChecks()
				.AddCheck<CachedRecordsHealthCheck>("cached-records", tags: [Deploy], timeout: CheckTimeout);
			return services;
		}

		public static void MapHmsHealthChecks(this IEndpointRouteBuilder endpoints)
		{
			var health = endpoints.MapGroup("/health").AllowAnonymous().ExcludeFromDescription();
			health.MapGet("/live", () => Results.Ok(new HealthAnswer(nameof(HealthStatus.Healthy), BuildCommit, [])));
			health.MapGet("/ready", (HealthReports reports, CancellationToken token) => AnswerAsync(reports, Ready, token));
			health.MapGet("/deploy", (HealthReports reports, CancellationToken token) => AnswerAsync(reports, Deploy, token));
		}

		private static async Task<IResult> AnswerAsync(HealthReports reports, string tag, CancellationToken cancellationToken)
		{
			var report = await reports.GetAsync(tag, cancellationToken);
			var checks = report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString());
			return Results.Json(
				new HealthAnswer(report.Status.ToString(), BuildCommit, checks),
				statusCode: report.Status == HealthStatus.Unhealthy ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status200OK);
		}

		private sealed record HealthAnswer(string Status, string Version, Dictionary<string, string> Checks);
	}
}
