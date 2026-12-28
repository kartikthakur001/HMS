using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>
	/// Slows password guessing. Every sign-in attempt, right or wrong, counts against two fixed windows:
	/// <list type="bullet">
	/// <item>one email from one client address: <see cref="AttemptsPerAccountAndIp"/> per <see cref="Window"/>;</item>
	/// <item>one client address, any email: <see cref="AttemptsPerIp"/> per <see cref="Window"/>.</item>
	/// </list>
	/// There is deliberately no limit on an email across addresses: anyone could use it to lock the owner out.
	/// </summary>
	/// <remarks>
	/// The address limit applies only to a public address. A private or missing one means the host didn't pass the real
	/// client through, so every caller would share it and one attacker could block all sign-ins.
	/// Counts are in memory, per app instance; the demo runs one instance.
	/// </remarks>
	public sealed class LoginThrottle : IDisposable
	{
		public const int AttemptsPerAccountAndIp = 10;
		public const int AttemptsPerIp = 50;
		public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
		public const string PublicMessage = "Too many sign-in attempts. Try again in a few minutes.";

		private static readonly Meter Meter = new("HMS.Auth");
		private static readonly Counter<long> Failed = Meter.CreateCounter<long>("auth.signin.failed");
		private static readonly Counter<long> Throttled = Meter.CreateCounter<long>("auth.signin.throttled");

		private readonly PartitionedRateLimiter<Attempt> _limiter = PartitionedRateLimiter.CreateChained(
			// The address limit goes first, so a blocked address can't keep creating per-email counters.
			PartitionedRateLimiter.Create<Attempt, string>(attempt => IsPublic(attempt.ClientIp)
				? Limit(attempt.ClientIp!.ToString(), AttemptsPerIp)
				: RateLimitPartition.GetNoLimiter(string.Empty)),
			PartitionedRateLimiter.Create<Attempt, string>(attempt =>
				Limit($"{attempt.ClientIp}|{attempt.Email}", AttemptsPerAccountAndIp)));

		/// <returns>False when the caller has to wait <paramref name="retryAfter"/> before trying again.</returns>
		public bool TryAcquire(IPAddress? clientIp, string? email, out TimeSpan retryAfter)
		{
			using var lease = _limiter.AttemptAcquire(new Attempt(clientIp, AuthService.NormalizeEmail(email ?? string.Empty)));
			if (lease.IsAcquired)
			{
				retryAfter = TimeSpan.Zero;
				return true;
			}

			retryAfter = lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : Window;
			Throttled.Add(1);
			return false;
		}

		public static void RecordFailure() => Failed.Add(1);

		public void Dispose() => _limiter.Dispose();

		private static RateLimitPartition<string> Limit(string key, int permits) =>
			RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
			{
				PermitLimit = permits,
				Window = Window,
				QueueLimit = 0,
			});

		private static bool IsPublic(IPAddress? address)
		{
			if (address is null)
			{
				return false;
			}

			var ip = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
			if (IPAddress.IsLoopback(ip))
			{
				return false;
			}

			if (ip.AddressFamily == AddressFamily.InterNetworkV6)
			{
				return !ip.IsIPv6LinkLocal && !ip.IsIPv6UniqueLocal;
			}

			var bytes = ip.GetAddressBytes();
			return !(bytes[0] == 10
				|| (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
				|| (bytes[0] == 192 && bytes[1] == 168)
				|| (bytes[0] == 169 && bytes[1] == 254)
				|| (bytes[0] == 100 && bytes[1] is >= 64 and <= 127));
		}

		private sealed record Attempt(IPAddress? ClientIp, string Email);
	}
}
