using Microsoft.AspNetCore.Authorization;

namespace Common.Authorization
{
	/// <summary>
	/// Named policies, kept apart from plain role checks so that who holds them can change in one place.
	/// </summary>
	public static class AppPolicies
	{
		/// <summary>
		/// Directory management: adding doctor records and assigning roles to users.
		/// Together with <see cref="DisableAccounts"/> and <see cref="Impersonate"/>, these are the only
		/// writes Admin can make; everything else Admin does is read-only.
		/// </summary>
		public const string ManageDirectory = "ManageDirectory";

		/// <summary>
		/// Disabling and re-enabling doctor and patient logins. Held by Admin. A disabled login can't sign in,
		/// and is deleted for good, with its linked record, once it has stayed disabled for the grace period
		/// (AccountRemoval:GraceDays, 10 by default). Admin accounts can't be disabled.
		/// </summary>
		public const string DisableAccounts = "DisableAccounts";

		/// <summary>
		/// Immediate, permanent deletion over HTTP. Nobody holds this: permanent deletion only happens through
		/// the scheduled purge of accounts that stayed disabled past the grace period.
		/// </summary>
		public const string HardDelete = "HardDelete";

		/// <summary>
		/// Getting a token that acts as another (non-admin) user. Writes made with that token are
		/// audit-logged, and can be switched off with Impersonation:AllowWrites=false.
		/// </summary>
		public const string Impersonate = "Impersonate";

		public static void Configure(AuthorizationOptions options)
		{
			options.AddPolicy(ManageDirectory, policy => policy
				.RequireAuthenticatedUser()
				.RequireRole(AppRoles.Admin));

			options.AddPolicy(Impersonate, policy => policy
				.RequireAuthenticatedUser()
				.RequireRole(AppRoles.Admin));

			options.AddPolicy(DisableAccounts, policy => policy
				.RequireAuthenticatedUser()
				.RequireRole(AppRoles.Admin));

			options.AddPolicy(HardDelete, policy => policy
				.RequireAuthenticatedUser()
				.RequireAssertion(_ => false));
		}
	}
}
