namespace AuthenticationMicroservice.Repository
{
	/// <summary>
	/// Thrown when a sign-up uses an email that already has a login. The API answers 409 with
	/// <see cref="PublicMessage"/>, which names no account details. A sign-up form can't hide that an email is
	/// taken without email verification, so the sign-up rate limit (<see cref="SignUpRateLimit"/>) is what slows
	/// anyone probing for registered emails.
	/// </summary>
	public sealed class EmailAlreadyRegisteredException : Exception
	{
		public const string PublicMessage = "This email can't be used to sign up. If you already have an account, sign in instead.";

		public EmailAlreadyRegisteredException() : base(PublicMessage)
		{
		}
	}
}
