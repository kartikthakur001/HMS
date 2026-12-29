namespace Common.Authorization
{
	/// <summary>
	/// Claim names issued in the HMS JWT. Inbound claim mapping is switched off in the
	/// Mono host, so these names reach the API (and the frontend) exactly as written here.
	/// </summary>
	public static class AppClaims
	{
		public const string UserId = "Id";
		public const string UserName = "UserName";
		public const string Role = "role";

		/// <summary>The patient record this login acts for. Present only when an admin has linked one.</summary>
		public const string PatientId = "PatientId";

		/// <summary>The doctor record this login acts for. Present only when an admin has linked one.</summary>
		public const string DoctorId = "DoctorId";

		/// <summary>
		/// The account's session version when the token was issued. Changing the password raises the account's version,
		/// which ends every earlier token. Missing on tokens issued before this claim existed; that reads as 0.
		/// </summary>
		public const string SessionVersion = "SessionVersion";

		/// <summary>
		/// Present only on a token the admin got by impersonating another user: the admin's own user id.
		/// Everything else in such a token describes the impersonated user.
		/// </summary>
		public const string ImpersonatorId = "ImpersonatorId";
	}
}
