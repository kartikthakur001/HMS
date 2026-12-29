using System.Security.Claims;
using AuthenticationMicroservice.Entities;
using Common.Authorization;
using System.Diagnostics.Metrics;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>What a token must still agree with for its holder to be let in.</summary>
	public sealed record AccountSnapshot(bool Exists, bool Disabled, string Role, Guid? PatientId, Guid? DoctorId, int SessionVersion = 0)
	{
		public static readonly AccountSnapshot Missing = new(false, true, string.Empty, null, null);

		public static AccountSnapshot From(User? user) => user is null
			? Missing
			: new(true, user.IsDisabled, user.GetEffectiveRole(), user.PatientId, user.DoctorId, user.GetSessionVersion());
	}

	/// <summary>
	/// Cache of <see cref="AccountSnapshot"/> per user in the shared distributed cache (Redis in the Mono host), so the
	/// per-request check costs one database read per user per <see cref="Ttl"/> across all instances.
	/// <para>
	/// Consistency: <see cref="AuthService"/> calls <see cref="InvalidateAsync"/> after every disable, enable, role change,
	/// password change and removal (purge included). Because the entry lives in Redis, every instance sees the change on its next request.
	/// <see cref="Ttl"/> is only a backstop that bounds staleness if an invalidation is lost.
	/// </para>
	/// <para>
	/// Failure contract: the cache never decides access on its own. A Redis error or a call slower than
	/// <see cref="OperationTimeout"/> is treated as a miss, so <see cref="AccountStatusService"/> reads the database
	/// (fail to source of truth, not fail open or fail closed). After a failure, reads and writes skip Redis for
	/// <see cref="BreakDuration"/> so an outage costs one timeout per instance per window instead of one per request.
	/// Invalidations always try Redis, even while the breaker is open, because a lost invalidation is the one failure
	/// that can let a disabled account in (for at most <see cref="Ttl"/>).
	/// </para>
	/// </summary>
	public class AccountStatusCache
	{
		public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);
		public static readonly TimeSpan OperationTimeout = TimeSpan.FromMilliseconds(250);
		public static readonly TimeSpan BreakDuration = TimeSpan.FromSeconds(15);

		public const string MeterName = "HMS.AccountStatusCache";
		private static readonly Meter Meter = new(MeterName);
		private static readonly Counter<long> Hits = Meter.CreateCounter<long>("account_status_cache.hits");
		private static readonly Counter<long> Misses = Meter.CreateCounter<long>("account_status_cache.misses");
		private static readonly Counter<long> Errors = Meter.CreateCounter<long>("account_status_cache.errors", description: "Distributed cache calls that failed or timed out, tagged by operation.");
		private static readonly Counter<long> Skipped = Meter.CreateCounter<long>("account_status_cache.skipped", description: "Reads and writes skipped while the breaker was open.");

		private readonly IDistributedCache _cache;
		private readonly TimeProvider _clock;
		private readonly ILogger<AccountStatusCache> _logger;

		// UTC ticks until which reads and writes bypass Redis; 0 when closed.
		private long _skipUntilTicks;

		public AccountStatusCache(IDistributedCache cache, TimeProvider clock, ILogger<AccountStatusCache> logger)
		{
			_cache = cache;
			_clock = clock;
			_logger = logger;
		}

		/// <returns>The cached snapshot, or null on a miss, a Redis failure, or while the breaker is open.</returns>
		public async Task<AccountSnapshot?> GetAsync(Guid userId)
		{
			if (IsBreakerOpen())
			{
				Skipped.Add(1, new KeyValuePair<string, object?>("operation", "get"));
				return null;
			}

			try
			{
				var bytes = await _cache.GetAsync(Key(userId)).WaitAsync(OperationTimeout, _clock);
				if (bytes is null)
				{
					Misses.Add(1);
					return null;
				}

				Hits.Add(1);
				return JsonSerializer.Deserialize<AccountSnapshot>(bytes);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				OnFailure(ex, "get", userId);
				return null;
			}
		}

		public async Task SetAsync(Guid userId, AccountSnapshot snapshot)
		{
			if (IsBreakerOpen())
			{
				Skipped.Add(1, new KeyValuePair<string, object?>("operation", "set"));
				return;
			}

			try
			{
				var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl };
				await _cache.SetAsync(Key(userId), JsonSerializer.SerializeToUtf8Bytes(snapshot), options).WaitAsync(OperationTimeout, _clock);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				OnFailure(ex, "set", userId);
			}
		}

		/// <summary>
		/// Drops the user's entry for every instance. Never throws: the account change is already saved, and a failed
		/// invalidation is bounded by <see cref="Ttl"/>, so it is logged as an error rather than undoing the change.
		/// </summary>
		public async Task InvalidateAsync(Guid userId)
		{
			try
			{
				await _cache.RemoveAsync(Key(userId)).WaitAsync(OperationTimeout, _clock);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				Errors.Add(1, new KeyValuePair<string, object?>("operation", "invalidate"));
				OpenBreaker();
				_logger.LogError(ex,
					"Account status invalidation failed for user {UserId}; other instances may accept its old status for up to {Ttl}",
					userId, Ttl);
			}
		}

		public static string Key(Guid userId) => "account-status:" + userId;

		private bool IsBreakerOpen() => _clock.GetUtcNow().UtcTicks < Interlocked.Read(ref _skipUntilTicks);

		private void OpenBreaker() => Interlocked.Exchange(ref _skipUntilTicks, (_clock.GetUtcNow() + BreakDuration).UtcTicks);

		private void OnFailure(Exception ex, string operation, Guid userId)
		{
			Errors.Add(1, new KeyValuePair<string, object?>("operation", operation));
			var wasOpen = IsBreakerOpen();
			OpenBreaker();
			if (!wasOpen)
			{
				// Once per window, not once per request, so an outage doesn't flood the logs.
				_logger.LogWarning(ex,
					"Account status cache {Operation} failed for user {UserId}; reading account status from the database for the next {BreakDuration}",
					operation, userId, BreakDuration);
			}
		}
	}

	/// <summary>
	/// Checked on every authenticated request: refuses a token whose user has been disabled or deleted, or whose
	/// role or linked record no longer matches the account, or whose password has changed since, so changes don't wait for the token to expire.
	/// An impersonation token also needs its admin to still be an admin.
	/// </summary>
	public class AccountStatusService
	{
		private readonly CosmosDbContext _context;
		private readonly AccountStatusCache _cache;

		public AccountStatusService(CosmosDbContext context, AccountStatusCache cache)
		{
			_context = context;
			_cache = cache;
		}

		/// <returns>Null when the token is still good, otherwise the reason it was refused.</returns>
		public async Task<string?> GetRefusalReasonAsync(ClaimsPrincipal principal)
		{
			if (principal.GetUserId() is not Guid userId)
			{
				return "token has no user id";
			}

			var account = await GetAsync(userId);
			if (!account.Exists)
			{
				return "account no longer exists";
			}

			if (account.Disabled)
			{
				return "account is disabled";
			}

			var tokenRole = principal.FindFirst(AppClaims.Role)?.Value;
			if (tokenRole != account.Role || principal.GetPatientId() != account.PatientId || principal.GetDoctorId() != account.DoctorId)
			{
				return "account role or linked record changed; sign in again";
			}

			// Lower, not different: a stale cache entry must not refuse the token just issued after a password change.
			if (principal.GetSessionVersion() < account.SessionVersion)
			{
				return "password changed; sign in again";
			}

			if (principal.GetImpersonatorId() is Guid adminId)
			{
				var admin = await GetAsync(adminId);
				if (!admin.Exists || admin.Disabled || admin.Role != AppRoles.Admin)
				{
					return "impersonating admin is no longer an admin";
				}
			}

			return null;
		}

		private async Task<AccountSnapshot> GetAsync(Guid userId)
		{
			if (await _cache.GetAsync(userId) is AccountSnapshot cached)
			{
				return cached;
			}

			var snapshot = AccountSnapshot.From(await _context.Users.FindAsync(userId));
			await _cache.SetAsync(userId, snapshot);
			return snapshot;
		}
	}
}
