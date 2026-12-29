using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AuthenticationMicroservice.Invites
{
	/// <summary>What happened to an invite. <see cref="EmailSent"/> false means the doctor has not received a link.</summary>
	public sealed record InviteResult(Guid UserId, string Email, bool EmailSent, string? Problem);

	/// <summary>
	/// Doctor logins that start with no password. The admin gives an email; the doctor sets their own password from a
	/// single-use link. Such a login can't sign in until then, because it has no password hash.
	/// </summary>
	public class DoctorInvites
	{
		public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(48);

		public const string NotConfiguredProblem = "Email isn't set up on the server, so no invite was sent. Add the Gmail settings, then use Resend invite.";
		public const string SendFailedProblem = "The email couldn't be sent. Use Resend invite to try again.";

		private readonly CosmosDbContext _context;
		private readonly IAuth _auth;
		private readonly IEmailSender _email;
		private readonly InviteOptions _options;
		private readonly UserPasswordService _passwords;
		private readonly TimeProvider _clock;
		private readonly ILogger<DoctorInvites> _logger;

		public DoctorInvites(CosmosDbContext context, IAuth auth, IEmailSender email, IOptions<InviteOptions> options,
			UserPasswordService passwords, TimeProvider clock, ILogger<DoctorInvites> logger)
		{
			_context = context;
			_auth = auth;
			_email = email;
			_options = options.Value;
			_passwords = passwords;
			_clock = clock;
			_logger = logger;
		}

		/// <summary>
		/// Creates the login for a doctor record and emails the link, in one write. If the record already has a login
		/// whose invite was never accepted, moves it to <paramref name="email"/> (fixing a typo) and sends a new link.
		/// </summary>
		public async Task<InviteResult> InviteAsync(Guid doctorId, string name, string email, CancellationToken cancellationToken)
		{
			var address = AuthService.NormalizeEmail(email);
			var user = await _context.Users.FirstOrDefaultAsync(u => u.DoctorId == doctorId, cancellationToken);
			if (user is not null)
			{
				RequirePending(user);
			}

			if (user?.Email != address && await _auth.IsEmailRegistered(address, cancellationToken))
			{
				throw new EmailAlreadyRegisteredException();
			}

			if (user is null)
			{
				user = new User(name.Trim(), address, AppRoles.Doctor) { Id = Guid.NewGuid() };
				user.AssignRole(AppRoles.Doctor, patientId: null, doctorId);
				_context.Users.Add(user);
			}
			else if (user.Email != address)
			{
				user.ChangeEmail(address);
				// The old link went to the old address, so it must stop working even if nothing can be sent now.
				user.ClearInvite();
			}

			return await IssueAsync(user, cancellationToken);
		}

		/// <summary>Sends a new link, which voids the previous one.</summary>
		public async Task<InviteResult> ResendAsync(Guid userId, CancellationToken cancellationToken)
		{
			var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken)
				?? throw new KeyNotFoundException($"User {userId} was not found.");
			RequirePending(user);
			return await IssueAsync(user, cancellationToken);
		}

		/// <summary>
		/// Sets the password if the token is the current, unexpired one, and uses the token up. Returns false for every
		/// refusal, so the caller can't tell which check failed.
		/// </summary>
		public async Task<bool> AcceptAsync(string token, string password, CancellationToken cancellationToken)
		{
			if (!OneTimeToken.TryReadUserId(token, out var userId))
			{
				return false;
			}

			var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);
			if (user?.InviteTokenHash is null || user.IsDisabled
				|| user.InviteExpiresAt <= _clock.GetUtcNow().UtcDateTime
				|| !OneTimeToken.Matches(token, user.InviteTokenHash))
			{
				return false;
			}

			_passwords.SetPassword(user, password);
			user.ClearInvite();
			try
			{
				await _context.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				// Used twice at once, or resent while being used: the other write won.
				return false;
			}

			_logger.LogInformation("Invite accepted by user {UserId}", user.Id);
			return true;
		}

		private static void RequirePending(User user)
		{
			if (!user.IsInvitePending)
			{
				throw new InvalidOperationException("This doctor already has a password, so there is no invite to send.");
			}

			if (user.IsDisabled)
			{
				throw new InvalidOperationException("This login is removed. Reactivate it before sending an invite.");
			}
		}

		// Saves before sending, so a link that arrives always works. With no way to send, an earlier link is kept.
		private async Task<InviteResult> IssueAsync(User user, CancellationToken cancellationToken)
		{
			var page = _options.SetPasswordPage();
			if (!_email.IsConfigured || page is null)
			{
				await _context.SaveChangesAsync(cancellationToken);
				_logger.LogWarning("No invite sent to user {UserId}: Gmail or Invites:FrontendUrl is not configured", user.Id);
				return new InviteResult(user.Id, user.Email, EmailSent: false, NotConfiguredProblem);
			}

			var token = OneTimeToken.Create(user.Id);
			user.SetInvite(OneTimeToken.Hash(token), _clock.GetUtcNow().UtcDateTime.Add(LinkLifetime));
			await _context.SaveChangesAsync(cancellationToken);

			// The link is already saved, so the email goes out even if the admin has left the page (the sender has its own timeout).
			// The token goes after '#', which browsers never send to a server, so it stays out of access logs.
			var sent = await _email.TrySendAsync(Compose(user, $"{page}#token={token}"), CancellationToken.None);
			if (sent)
			{
				_logger.LogInformation("Invite sent to user {UserId}", user.Id);
			}

			return new InviteResult(user.Id, user.Email, sent, sent ? null : SendFailedProblem);
		}

		private static EmailMessage Compose(User user, string link) => new(
			user.Email,
			user.Name,
			"Set your HMS password",
			$"""
			Hello {user.Name},

			An HMS account was created for you. Open this link to set your password:

			{link}

			The link works once and expires in {LinkLifetime.TotalHours} hours. If it has expired, ask your admin to send a new one.
			If you weren't expecting this email, you can ignore it.
			""");
	}
}
