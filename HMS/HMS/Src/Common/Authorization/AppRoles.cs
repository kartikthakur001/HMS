namespace Common.Authorization
{
	/// <summary>
	/// The three roles a user can hold. The value is what goes into the JWT "role" claim
	/// and what <c>[Authorize(Roles = ...)]</c> compares against, so it is case sensitive.
	/// </summary>
	public static class AppRoles
	{
		public const string Patient = "Patient";
		public const string Doctor = "Doctor";

		/// <summary>
		/// Oversight: can see every patient, doctor and appointment, but takes no clinical action
		/// (no booking, cancelling, records or schedules). Its only writes are under
		/// <see cref="AppPolicies.ManageDirectory"/>, <see cref="AppPolicies.DisableAccounts"/> and
		/// <see cref="AppPolicies.Impersonate"/>. There is one admin, created from configuration at
		/// startup; the API never grants this role.
		/// </summary>
		public const string Admin = "Admin";

		// Comma-separated role lists for [Authorize(Roles = ...)]. ASP.NET Core treats a comma as OR.
		public const string PatientOrDoctor = Patient + "," + Doctor;
		public const string AdminOrDoctor = Admin + "," + Doctor;
		public const string AdminOrPatient = Admin + "," + Patient;
		public const string All = Admin + "," + Doctor + "," + Patient;

		public static readonly IReadOnlyList<string> Known = [Patient, Doctor, Admin];

		/// <summary>Role given to self-registered users and to legacy users stored without a role.</summary>
		public const string Default = Patient;

		public static bool IsKnown(string? role) => role is not null && Known.Contains(role);
	}
}
