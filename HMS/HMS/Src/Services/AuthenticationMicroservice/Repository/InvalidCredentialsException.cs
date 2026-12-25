namespace AuthenticationMicroservice.Repository
{
	/// <summary>
	/// Thrown by <see cref="IAuth.Login"/> when a sign-in is refused: unknown email, wrong password, missing fields or
	/// a disabled account. The API answers every one of these with the same 401 and the same message, so a caller can't
	/// tell which accounts exist or are disabled. <see cref="Reason"/> is for server logs only and is never returned.
	/// </summary>
	public sealed class InvalidCredentialsException : Exception
	{
		public const string PublicMessage = "Invalid email or password.";

		public InvalidCredentialsException(string reason) : base(PublicMessage)
		{
			Reason = reason;
		}

		public string Reason { get; }
	}
}
