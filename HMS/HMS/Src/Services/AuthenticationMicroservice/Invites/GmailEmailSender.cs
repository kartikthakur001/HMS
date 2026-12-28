// SendAsync(MimeMessage) is an extension method in the MailKit namespace since 5.0.
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AuthenticationMicroservice.Invites
{
	/// <summary>
	/// Sends through Gmail's SMTP server, one connection per message: invites are rare, so there is nothing to pool.
	/// No retry: the admin resends, which avoids a doctor getting the same invite twice.
	/// </summary>
	public class GmailEmailSender : IEmailSender
	{
		private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(15);

		private readonly GmailOptions _options;
		private readonly ILogger<GmailEmailSender> _logger;

		public GmailEmailSender(IOptions<GmailOptions> options, ILogger<GmailEmailSender> logger)
		{
			_options = options.Value;
			_logger = logger;
		}

		public bool IsConfigured =>
			!string.IsNullOrWhiteSpace(_options.Address) && !string.IsNullOrWhiteSpace(_options.AppPassword);

		public async Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken)
		{
			if (!IsConfigured)
			{
				return false;
			}

			// One deadline for the whole exchange, so a stalled server can't hold the admin's request open.
			using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			deadline.CancelAfter(SendTimeout);

			try
			{
				using var mail = new MimeMessage();
				mail.From.Add(new MailboxAddress(_options.SenderName, _options.Address.Trim()));
				mail.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
				mail.Subject = message.Subject;
				mail.Body = new TextPart("plain") { Text = message.TextBody };

				using var client = new SmtpClient();
				await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.StartTls, deadline.Token);
				// Google shows app passwords in groups of four; the spaces are not part of the password.
				await client.AuthenticateAsync(_options.Address.Trim(), _options.AppPassword.Replace(" ", string.Empty), deadline.Token);
				await client.SendAsync(mail, deadline.Token);
				await client.DisconnectAsync(quit: true, deadline.Token);
				return true;
			}
			catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
			{
				// The server's reply can name the address, never the message body, link or app password.
				var status = ex is SmtpCommandException command ? command.StatusCode.ToString() : "none";
				_logger.LogError(ex, "Sending email through Gmail failed, SMTP status {Status}", status);
				return false;
			}
		}
	}
}
