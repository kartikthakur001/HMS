namespace AuthenticationMicroservice.Invites
{
	public sealed record EmailMessage(string ToAddress, string ToName, string Subject, string TextBody);

	/// <summary>The one seam to the mail provider, so it can be changed without touching the invite rules.</summary>
	public interface IEmailSender
	{
		/// <summary>False when the settings needed to send are missing or unusable.</summary>
		bool IsConfigured { get; }

		/// <summary>
		/// Sends one message. Returns false if the provider could not be reached or refused it; the failure is logged
		/// without the message body, which can carry a one-time link.
		/// </summary>
		Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken);
	}
}
