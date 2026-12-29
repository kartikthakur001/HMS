namespace AuthenticationMicroservice.Invites
{
	/// <summary>The "Invites" configuration section.</summary>
	public class InviteOptions
	{
		public const string SectionName = "Invites";

		/// <summary>
		/// The frontend's origin, used to build the link in the email. Set explicitly: taking it from the request
		/// would let a forged Host or Origin header send the token to another site.
		/// </summary>
		public string FrontendUrl { get; set; } = string.Empty;

		/// <returns>The set-password page, or null unless FrontendUrl is https (http is allowed for localhost).</returns>
		public Uri? SetPasswordPage() => Page("/set-password");

		/// <returns>The reset-password page, under the same rule.</returns>
		public Uri? ResetPasswordPage() => Page("/reset-password");

		private Uri? Page(string path)
		{
			if (!Uri.TryCreate(FrontendUrl.Trim(), UriKind.Absolute, out var origin))
			{
				return null;
			}

			var secure = origin.Scheme == Uri.UriSchemeHttps || (origin.Scheme == Uri.UriSchemeHttp && origin.IsLoopback);
			return secure ? new Uri(origin, path) : null;
		}
	}
}
