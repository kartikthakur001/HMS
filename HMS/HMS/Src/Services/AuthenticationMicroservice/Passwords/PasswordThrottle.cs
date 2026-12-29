using System.Net;
using System.Threading.RateLimiting;
using AuthenticationMicroservice.Repository;

namespace AuthenticationMicroservice.Passwords
{
	/// <summary>
	/// Limits for the two password flows. A refusal never depends on whether the email has an account.
	/// <list type="bullet">
	/// <item>Reset requests, one client address: <see cref="ResetRequestsPerIp"/> per <see cref="IpWindow"/>.</item>
	/// <item>Reset requests, one email from any address: <see cref="ResetRequestsPerEmail"/> per <see cref="EmailWindow"/>,
	/// so nobody's inbox can be flooded. Someone else can use these up, but every one of them mails the owner a link,
	/// and the newest link works for as long as the window lasts, so the owner is not locked out.</item>
	/// <item>Password changes, one user: <see cref="ChangesPerUser"/> per <see cref="IpWindow"/>, so a stolen session
	/// can't be used to guess the current password.</item>
	/// </list>
	/// </summary>
	/// <remarks>Counts are in memory, per app instance, like <see cref="LoginThrottle"/>.</remarks>
	public sealed class PasswordThrottle : IDisposable
	{
		public const int ResetRequestsPerIp = 20;
		public const int ResetRequestsPerEmail = 3;
		public const int ChangesPerUser = 10;
		public static readonly TimeSpan IpWindow = TimeSpan.FromMinutes(15);
		public static readonly TimeSpan EmailWindow = PasswordResets.LinkLifetime;

		private readonly PartitionedRateLimiter<ResetRequest> _resetRequests = PartitionedRateLimiter.CreateChained(
			// The address limit goes first, so a blocked address can't use up an email's requests.
			PartitionedRateLimiter.Create<ResetRequest, string>(request => ClientAddress.IsPublic(request.ClientIp)
				? Limit(request.ClientIp!.ToString(), ResetRequestsPerIp, IpWindow)
				: RateLimitPartition.GetNoLimiter(string.Empty)),
			PartitionedRateLimiter.Create<ResetRequest, string>(request => Limit(request.Email, ResetRequestsPerEmail, EmailWindow)));

		private readonly PartitionedRateLimiter<Guid> _changes =
			PartitionedRateLimiter.Create<Guid, Guid>(userId => Limit(userId, ChangesPerUser, IpWindow));

		/// <returns>False when the caller has to wait <paramref name="retryAfter"/> before trying again.</returns>
		public bool TryAcquireResetRequest(IPAddress? clientIp, string email, out TimeSpan retryAfter)
		{
			using var lease = _resetRequests.AttemptAcquire(new ResetRequest(clientIp, AuthService.NormalizeEmail(email)));
			return Read(lease, EmailWindow, out retryAfter);
		}

		/// <returns>False when the user has to wait <paramref name="retryAfter"/> before trying again.</returns>
		public bool TryAcquireChange(Guid userId, out TimeSpan retryAfter)
		{
			using var lease = _changes.AttemptAcquire(userId);
			return Read(lease, IpWindow, out retryAfter);
		}

		public void Dispose()
		{
			_resetRequests.Dispose();
			_changes.Dispose();
		}

		private static bool Read(RateLimitLease lease, TimeSpan window, out TimeSpan retryAfter)
		{
			if (lease.IsAcquired)
			{
				retryAfter = TimeSpan.Zero;
				return true;
			}

			retryAfter = lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : window;
			return false;
		}

		private static RateLimitPartition<TKey> Limit<TKey>(TKey key, int permits, TimeSpan window) =>
			RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
			{
				PermitLimit = permits,
				Window = window,
				QueueLimit = 0,
			});

		private sealed record ResetRequest(IPAddress? ClientIp, string Email);
	}
}
