namespace AuthenticationMicroservice.Invites
{
	/// <summary>The "Gmail" configuration section (Gmail__Address and so on as App Service settings).</summary>
	public class GmailOptions
	{
		public const string SectionName = "Gmail";

		/// <summary>The Gmail account that sends the invites.</summary>
		public string Address { get; set; } = string.Empty;

		/// <summary>A Google app password for that account, not its sign-in password. Never logged.</summary>
		public string AppPassword { get; set; } = string.Empty;

		public string SenderName { get; set; } = "HMS";

		public string Host { get; set; } = "smtp.gmail.com";

		/// <summary>587 with STARTTLS. Azure blocks port 25, not this one.</summary>
		public int Port { get; set; } = 587;
	}
}
