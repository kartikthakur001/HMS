using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AuthorizationTests
{
	/// <summary>
	/// The account-status cache now lives in the shared distributed cache (Redis in production). These tests model
	/// two API instances as two AccountStatusCache/AuthService pairs over one shared database and one shared cache.
	/// </summary>
	public class AccountStatusCacheTests
	{
		private const string Password = "correct horse battery";

		private readonly CosmosDbContext _db = new(new DbContextOptionsBuilder<CosmosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options);

		private readonly IDistributedCache _shared = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
		private readonly ManualClock _clock = new();

		[Fact]
		public async Task DisableOnOneInstance_IsRefusedOnAnotherInstance_OnItsNextRequest()
		{
			var instanceA = NewCache(_shared);
			var instanceB = NewCache(_shared);
			var authB = NewAuth(instanceB);
			var admin = await SeedAdmin(authB);
			var id = await authB.RegistorUser("Asha", "asha@test.com", Password);
			var token = Principal(await authB.Login(new LoginRequest("asha@test.com", Password)));
			var statusOnA = new AccountStatusService(_db, instanceA);

			Assert.Null(await statusOnA.GetRefusalReasonAsync(token)); // A has now cached "active"

			await authB.Disable(admin, id); // the admin's request lands on B

			Assert.Equal("account is disabled", await statusOnA.GetRefusalReasonAsync(token));
		}

		[Fact]
		public async Task CachedStatus_IsServedWithoutTheDatabase_UntilInvalidated()
		{
			var cache = NewCache(_shared);
			var auth = NewAuth(cache);
			var id = await auth.RegistorUser("Asha", "asha@test.com", Password);
			var token = Principal(await auth.Login(new LoginRequest("asha@test.com", Password)));
			var status = new AccountStatusService(_db, cache);
			Assert.Null(await status.GetRefusalReasonAsync(token));

			// Change the row behind the cache's back: the cached entry still answers...
			var user = await _db.Users.FindAsync(id);
			user!.Disable(DateTime.UtcNow);
			await _db.SaveChangesAsync();
			Assert.Null(await status.GetRefusalReasonAsync(token));

			// ...until the entry is dropped, which AuthService does on every account change.
			await cache.InvalidateAsync(id);
			Assert.Equal("account is disabled", await status.GetRefusalReasonAsync(token));
		}

		[Fact]
		public async Task Entry_IsWrittenWithTheTtl_AsABackstopForALostInvalidation()
		{
			var recording = new RecordingCache(_shared);
			var cache = NewCache(recording);
			var id = Guid.NewGuid();

			await cache.SetAsync(id, new AccountSnapshot(true, false, AppRoles.Patient, null, null));

			Assert.Equal(AccountStatusCache.Key(id), recording.LastKey);
			Assert.Equal(TimeSpan.FromSeconds(30), recording.LastOptions!.AbsoluteExpirationRelativeToNow);
			Assert.Equal(new AccountSnapshot(true, false, AppRoles.Patient, null, null), await cache.GetAsync(id));
		}

		[Fact]
		public async Task RedisDown_StatusCheckFallsBackToTheDatabase_AndStillRefusesADisabledAccount()
		{
			var down = new FailingCache();
			var cache = NewCache(down);
			var auth = NewAuth(cache);
			var admin = await SeedAdmin(auth);
			var id = await auth.RegistorUser("Asha", "asha@test.com", Password);
			var token = Principal(await auth.Login(new LoginRequest("asha@test.com", Password)));
			var status = new AccountStatusService(_db, cache);

			Assert.Null(await status.GetRefusalReasonAsync(token)); // active account still gets in

			await auth.Disable(admin, id); // the save succeeds even though invalidation fails

			Assert.True((await _db.Users.FindAsync(id))!.IsDisabled);
			Assert.Equal("account is disabled", await status.GetRefusalReasonAsync(token));
		}

		[Fact]
		public async Task RedisDown_BreakerSkipsRedisForTheBreakDuration_ThenTriesAgain()
		{
			var down = new FailingCache();
			var cache = NewCache(down);
			var id = Guid.NewGuid();

			Assert.Null(await cache.GetAsync(id));
			Assert.Equal(1, down.Calls);

			// While open, reads and writes don't touch Redis, so an outage costs one timeout per window.
			Assert.Null(await cache.GetAsync(id));
			await cache.SetAsync(id, AccountSnapshot.Missing);
			Assert.Equal(1, down.Calls);

			_clock.Advance(AccountStatusCache.BreakDuration + TimeSpan.FromSeconds(1));
			Assert.Null(await cache.GetAsync(id));
			Assert.Equal(2, down.Calls);
		}

		[Fact]
		public async Task Invalidation_AlwaysTriesRedis_EvenWhileTheBreakerIsOpen()
		{
			var down = new FailingCache();
			var cache = NewCache(down);
			var id = Guid.NewGuid();

			await cache.GetAsync(id); // opens the breaker
			await cache.InvalidateAsync(id);

			Assert.Equal(2, down.Calls);
		}

		[Fact]
		public async Task SlowRedis_IsTreatedAsAMiss_AfterTheOperationTimeout()
		{
			var cache = new AccountStatusCache(new HangingCache(), TimeProvider.System, NullLogger<AccountStatusCache>.Instance);

			var started = DateTime.UtcNow;
			Assert.Null(await cache.GetAsync(Guid.NewGuid()));

			Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(5));
		}

		private AccountStatusCache NewCache(IDistributedCache backing) =>
			new(backing, _clock, NullLogger<AccountStatusCache>.Instance);

		private AuthService NewAuth(AccountStatusCache cache)
		{
			var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)),
				["Jwt:Issuer"] = "test-issuer",
				["Jwt:Audience"] = "test-audience",
				["Jwt:Subject"] = "test-subject",
			}).Build();
			return new AuthService(_db, config, new UserPasswordService(), cache, NullLogger<AuthService>.Instance);
		}

		private static async Task<Guid> SeedAdmin(AuthService auth)
		{
			await auth.EnsureAdmin("Kartik", "admin@test.com", Password);
			var token = new JwtSecurityTokenHandler().ReadJwtToken(await auth.Login(new LoginRequest("admin@test.com", Password)));
			return Guid.Parse(token.Claims.First(c => c.Type == AppClaims.UserId).Value);
		}

		private static ClaimsPrincipal Principal(string token)
		{
			var claims = new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.ToList();
			return new ClaimsPrincipal(new ClaimsIdentity(claims, "test", AppClaims.UserName, AppClaims.Role));
		}

		private sealed class ManualClock : TimeProvider
		{
			private DateTimeOffset _now = new(2026, 12, 25, 0, 0, 0, TimeSpan.Zero);
			public override DateTimeOffset GetUtcNow() => _now;
			public void Advance(TimeSpan by) => _now += by;
		}

		private sealed class RecordingCache(IDistributedCache inner) : IDistributedCache
		{
			public string? LastKey { get; private set; }
			public DistributedCacheEntryOptions? LastOptions { get; private set; }
			public byte[]? Get(string key) => inner.Get(key);
			public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => inner.GetAsync(key, token);
			public void Refresh(string key) => inner.Refresh(key);
			public Task RefreshAsync(string key, CancellationToken token = default) => inner.RefreshAsync(key, token);
			public void Remove(string key) => inner.Remove(key);
			public Task RemoveAsync(string key, CancellationToken token = default) => inner.RemoveAsync(key, token);
			public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => inner.Set(key, value, options);
			public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
			{
				LastKey = key;
				LastOptions = options;
				return inner.SetAsync(key, value, options, token);
			}
		}

		/// <summary>Stands in for an unreachable Redis.</summary>
		private sealed class FailingCache : IDistributedCache
		{
			public int Calls { get; private set; }
			private Exception Fail() { Calls++; return new InvalidOperationException("Redis unreachable"); }
			public byte[]? Get(string key) => throw Fail();
			public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromException<byte[]?>(Fail());
			public void Refresh(string key) => throw Fail();
			public Task RefreshAsync(string key, CancellationToken token = default) => Task.FromException(Fail());
			public void Remove(string key) => throw Fail();
			public Task RemoveAsync(string key, CancellationToken token = default) => Task.FromException(Fail());
			public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw Fail();
			public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.FromException(Fail());
		}

		/// <summary>Stands in for a Redis that accepts the call and never answers.</summary>
		private sealed class HangingCache : IDistributedCache
		{
			public byte[]? Get(string key) => throw new NotSupportedException();
			public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => new TaskCompletionSource<byte[]?>().Task;
			public void Refresh(string key) => throw new NotSupportedException();
			public Task RefreshAsync(string key, CancellationToken token = default) => new TaskCompletionSource().Task;
			public void Remove(string key) => throw new NotSupportedException();
			public Task RemoveAsync(string key, CancellationToken token = default) => new TaskCompletionSource().Task;
			public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new NotSupportedException();
			public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => new TaskCompletionSource().Task;
		}
	}
}
