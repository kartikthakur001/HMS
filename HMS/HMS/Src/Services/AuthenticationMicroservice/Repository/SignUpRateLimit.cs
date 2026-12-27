using System.Threading.RateLimiting;
using Common.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>
	/// Limits anonymous sign-ups to <see cref="PermitsPerWindow"/> per client IP per <see cref="Window"/>, so a script
	/// can't fill the database or probe for registered emails. The admin (who creates doctor logins through the same
	/// register endpoint) is not limited. Over the limit the API answers 429 with a Retry-After header.
	/// </summary>
	/// <remarks>
	/// The limiter keeps its counts in memory, per app instance; the demo runs one instance. If the host doesn't pass the
	/// real client IP through (forwarded headers), every caller shares one bucket: the limit then applies site-wide,
	/// which is stricter, not looser.
	/// </remarks>
	public static class SignUpRateLimit
	{
		public const string PolicyName = "signup";
		public const int PermitsPerWindow = 5;
		public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

		public static IServiceCollection AddSignUpRateLimiting(this IServiceCollection services)
		{
			return services.AddRateLimiter(options =>
			{
				options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
				options.OnRejected = (context, _) =>
				{
					if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
					{
						context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
					}
					return ValueTask.CompletedTask;
				};
				options.AddPolicy(PolicyName, GetPartition);
			});
		}

		public static RateLimitPartition<string> GetPartition(HttpContext httpContext)
		{
			if (httpContext.User.IsInRole(AppRoles.Admin))
			{
				return RateLimitPartition.GetNoLimiter("admin");
			}

			var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
			return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
			{
				PermitLimit = PermitsPerWindow,
				Window = Window,
				QueueLimit = 0,
			});
		}
	}
}
