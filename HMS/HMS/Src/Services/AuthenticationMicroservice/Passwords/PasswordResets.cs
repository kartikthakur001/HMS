using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Invites;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AuthenticationMicroservice.Passwords
{
	/// <summary>What became of a reset request. Only logs and metrics see it, never the caller.</summary>
	public enum ResetIssue
	{
		Sent,
		SendFailed,
		NoAccount,
		NotEligible,
	}

	/// <summary>
	/// Reset links for patients and doctors who have a password. Built like <see cref="DoctorInvites"/>: a single-use
	/// token, stored only as a hash, sent through <see cref="IEmailSender"/>.
	/// </summary>
	public class PasswordResets
	{
		public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(1);

		private readonly CosmosDbContext _context;
		private readonly IEmailSender _email;
		private readonly InviteOptions _options;
		private readonly UserPasswordService _passwords;
		private readonly AccountStatusCache _statusCache;
		private readonly TimeProvider _clock;
		private readonly ILogger<PasswordResets> _logger;

		public PasswordResets(CosmosDbContext context, IEmailSender email, IOptions<InviteOptions> options,
			UserPasswordService passwords, AccountStatusCache statusCache, TimeProvider clock, ILogger<PasswordResets> logger)
		{
			_context = context;
			_email = email;
			_options = options.Value;
			_passwords = passwords;
			_statusCache = statusCache;
			_clock = clock;
			_logger = logger;
		}

		/// <summary>False when Gmail or Invites:FrontendUrl is not configured, so no link can be sent to anyone.</summary>
		public bool IsAvailable => _email.IsConfigured && _options.ResetPasswordPage() is not null;

		/// <summary>
		/// Emails a link, which voids the previous one. How long this takes depends on whether the account exists, so it
		/// must not run inside the caller's request; see <see cref="PasswordResetWorker"/>.
		/// </summary>
		public async Task<ResetIssue> IssueAsync(string email, CancellationToken cancellationToken)
		{
			var page = _options.ResetPasswordPage()
				?? throw new InvalidOperationException("Invites:FrontendUrl is not configured, so a reset link can't be built.");

			var user = await _context.FindUserByEmailAsync(email, cancellationToken);
			if (user is null)
			{
				_logger.LogInformation("Password reset requested for an email with no account");
				return ResetIssue.NoAccount;
			}

			if (!CanReset(user))
			{
				_logger.LogWarning("No reset link sent to user {UserId}: role {Role}, disabled {Disabled}, invite pending {InvitePending}",
					user.Id, user.GetEffectiveRole(), user.IsDisabled, user.IsInvitePending);
				return ResetIssue.NotEligible;
			}

			// Saved before sending, so a link that arrives always works.
			var token = OneTimeToken.Create(user.Id);
			user.SetReset(OneTimeToken.Hash(token), _clock.GetUtcNow().UtcDateTime.Add(LinkLifetime));
			await _context.SaveChangesAsync(cancellationToken);

			// The token goes after '#', which browsers never send to a server, so it stays out of access logs.
			if (!await _email.TrySendAsync(Compose(user, $"{page}#token={token}"), cancellationToken))
			{
				_logger.LogError("Reset link for user {UserId} could not be sent", user.Id);
				return ResetIssue.SendFailed;
			}

			_logger.LogInformation("Reset link sent to user {UserId}", user.Id);
			return ResetIssue.Sent;
		}

		/// <summary>
		/// Sets the password if the token is the current, unexpired one, uses the token up and ends every session.
		/// Returns false for every refusal, so the caller can't tell which check failed.
		/// </summary>
		public async Task<bool> ResetAsync(string token, string password, CancellationToken cancellationToken)
		{
			if (!OneTimeToken.TryReadUserId(token, out var userId))
			{
				return false;
			}

			var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);
			if (user?.ResetTokenHash is null || !CanReset(user)
				|| user.ResetExpiresAt <= _clock.GetUtcNow().UtcDateTime
				|| !OneTimeToken.Matches(token, user.ResetTokenHash))
			{
				return false;
			}

			_passwords.SetPassword(user, password);
			user.EndSessions();
			try
			{
				await _context.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				// Used twice at once, or replaced by a newer link while being used: the other write won.
				return false;
			}

			await _statusCache.InvalidateAsync(user.Id);
			_logger.LogInformation("Password reset by user {UserId}; earlier sessions ended", user.Id);
			return true;
		}

		// The admin is left out on purpose: that account comes from configuration, and a reset link would let anyone who
		// can read its mailbox take over the whole system. A login with no password yet needs its invite, not a reset.
		private static bool CanReset(User user) =>
			!user.IsDisabled && !user.IsInvitePending && user.GetEffectiveRole() != AppRoles.Admin;

		private static EmailMessage Compose(User user, string link) => new(
			user.Email,
			user.Name,
			"Reset your HMS password",
			$"""
			Hello {user.Name},

			Someone asked to reset the password for your HMS account. Open this link to choose a new one:

			{link}

			The link works once and expires in {LinkLifetime.TotalMinutes} minutes. Asking for another link cancels this one.
			If you didn't ask for this, ignore this email. Your password stays the same.
			""");
	}
}
