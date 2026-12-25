using System.Security.Claims;
using AuthenticationMicroservice.Entities;
using Common.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>What a token must still agree with for its holder to be let in.</summary>
	public sealed record AccountSnapshot(bool Exists, bool Disabled, string Role, Guid? PatientId, Guid? DoctorId)
	{
		public static readonly AccountSnapshot Missing = new(false, true, string.Empty, null, null);

		public static AccountSnapshot From(User? user) => user is null
			? Missing
			: new(true, user.IsDisabled, user.GetEffectiveRole(), user.PatientId, user.DoctorId);
	}

	/// <summary>
	/// Short-lived cache of <see cref="AccountSnapshot"/> per user, so the per-request check costs one database read
	/// per user per <see cref="Ttl"/>. <see cref="AuthService"/> drops a user's entry whenever it disables, enables,
	/// re-roles or deletes them, so in a single instance the change applies on the next request; with several
	/// instances, others notice within <see cref="Ttl"/>.
	/// </summary>
	public class AccountStatusCache
	{
		public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);

		private readonly IMemoryCache _cache;

		public AccountStatusCache(IMemoryCache cache)
		{
			_cache = cache;
		}

		public bool TryGet(Guid userId, out AccountSnapshot? snapshot) => _cache.TryGetValue(Key(userId), out snapshot);

		public void Set(Guid userId, AccountSnapshot snapshot) => _cache.Set(Key(userId), snapshot, Ttl);

		public void Invalidate(Guid userId) => _cache.Remove(Key(userId));

		private static string Key(Guid userId) => "account-status:" + userId;
	}

	/// <summary>
	/// Checked on every authenticated request: refuses a token whose user has been disabled or deleted, or whose
	/// role or linked record no longer matches the account, so changes don't wait for the token to expire.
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
			if (_cache.TryGet(userId, out var cached) && cached is not null)
			{
				return cached;
			}

			var snapshot = AccountSnapshot.From(await _context.Users.FindAsync(userId));
			_cache.Set(userId, snapshot);
			return snapshot;
		}
	}
}
