using System.Net;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Invites;
using AuthenticationMicroservice.Passwords;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AuthorizationTests
{
	public class PasswordResetsTests
	{
		private const string Email = "asha@test.com";
		private const string OldPassword = "correct horse battery";
		private const string NewPassword = "a brand new password";

		private readonly LosingSave _losingSave = new();
		private readonly CosmosDbContext _db;
		private readonly FakeSender _sender = new();
		private readonly FakeClock _clock = new();
		private readonly UserPasswordService _passwords = new();

		public PasswordResetsTests()
		{
			_db = new CosmosDbContext(new DbContextOptionsBuilder<CosmosDbContext>()
				.UseInMemoryDatabase(Guid.NewGuid().ToString())
				.AddInterceptors(_losingSave)
				.Options);
		}

		[Fact]
		public async Task ALink_SetsThePasswordOnce_AndEndsEarlierSessions()
		{
			var user = await Add(AppRoles.Patient);
			Assert.Equal(ResetIssue.Sent, await Resets().IssueAsync(" Asha@Test.com ", CancellationToken.None));
			var token = _sender.LastToken();
			Assert.Equal(OneTimeToken.Hash(token), user.ResetTokenHash);

			Assert.True(await Resets().ResetAsync(token, NewPassword, CancellationToken.None));

			Assert.Equal(PasswordCheck.Success, _passwords.Check(user, NewPassword));
			Assert.Equal(1, user.GetSessionVersion());
			Assert.False(await Resets().ResetAsync(token, "yet another password", CancellationToken.None));
		}

		[Fact]
		public async Task AnExpiredLink_IsRefused()
		{
			var user = await Add(AppRoles.Doctor);
			await Resets().IssueAsync(Email, CancellationToken.None);

			_clock.Now += PasswordResets.LinkLifetime;

			await AssertRefused(user, _sender.LastToken());
		}

		[Fact]
		public async Task ANewLink_VoidsTheOldOne()
		{
			var user = await Add(AppRoles.Patient);
			await Resets().IssueAsync(Email, CancellationToken.None);
			var first = _sender.LastToken();

			await Resets().IssueAsync(Email, CancellationToken.None);

			await AssertRefused(user, first);
			Assert.True(await Resets().ResetAsync(_sender.LastToken(), NewPassword, CancellationToken.None));
		}

		[Fact]
		public async Task AnInviteToken_IsNotAResetToken()
		{
			var user = await Add(AppRoles.Doctor);
			var token = OneTimeToken.Create(user.Id);
			user.SetInvite(OneTimeToken.Hash(token), _clock.Now.UtcDateTime.AddHours(1));
			await _db.SaveChangesAsync();

			await AssertRefused(user, token);
		}

		[Theory]
		[InlineData("")]
		[InlineData("not-a-token")]
		[InlineData("00000000000000000000000000000000.secret")]
		public async Task AMadeUpToken_IsRefused(string token)
		{
			Assert.False(await Resets().ResetAsync(token, NewPassword, CancellationToken.None));
		}

		[Fact]
		public async Task AnAccountDisabledAfterTheEmail_CannotUseTheLink()
		{
			var user = await Add(AppRoles.Patient);
			await Resets().IssueAsync(Email, CancellationToken.None);
			user.Disable(DateTime.UtcNow);
			await _db.SaveChangesAsync();

			await AssertRefused(user, _sender.LastToken());
		}

		[Fact]
		public async Task WhenAnotherWriteWins_TheResetIsRefused()
		{
			await Add(AppRoles.Patient);
			await Resets().IssueAsync(Email, CancellationToken.None);
			_losingSave.Enabled = true;

			Assert.False(await Resets().ResetAsync(_sender.LastToken(), NewPassword, CancellationToken.None));
		}

		[Fact]
		public async Task NothingIsSent_ToAnUnknown_Admin_Disabled_OrInvitedLogin()
		{
			Assert.Equal(ResetIssue.NoAccount, await Resets().IssueAsync("nobody@test.com", CancellationToken.None));

			await Add(AppRoles.Admin, "admin@test.com");
			Assert.Equal(ResetIssue.NotEligible, await Resets().IssueAsync("admin@test.com", CancellationToken.None));

			var disabled = await Add(AppRoles.Patient, "disabled@test.com");
			disabled.Disable(DateTime.UtcNow);
			_db.Users.Add(new User("Dr. Rao", "invited@test.com", AppRoles.Doctor));
			await _db.SaveChangesAsync();
			Assert.Equal(ResetIssue.NotEligible, await Resets().IssueAsync("disabled@test.com", CancellationToken.None));
			Assert.Equal(ResetIssue.NotEligible, await Resets().IssueAsync("invited@test.com", CancellationToken.None));

			Assert.Empty(_sender.Sent);
		}

		[Theory]
		[InlineData(true, "https://hms.example", true)]
		[InlineData(false, "https://hms.example", false)]
		[InlineData(true, "", false)]
		public void Availability_NeedsTheSenderAndTheFrontendAddress(bool sender, string frontendUrl, bool expected)
		{
			_sender.IsConfigured = sender;

			Assert.Equal(expected, Resets(frontendUrl).IsAvailable);
		}

		[Fact]
		public void Throttle_LimitsAnEmailAcrossAddresses_AndAnAddressAcrossEmails()
		{
			using var throttle = new PasswordThrottle();

			var toOneEmail = Enumerable.Range(1, 50).Count(i => throttle.TryAcquireResetRequest(IPAddress.Parse($"203.0.113.{i}"), i % 2 == 0 ? Email : " ASHA@test.com", out _));
			var fromOneAddress = Enumerable.Range(1, 50).Count(i => throttle.TryAcquireResetRequest(IPAddress.Parse("198.51.100.4"), $"user{i}@test.com", out _));

			Assert.Equal(PasswordThrottle.ResetRequestsPerEmail, toOneEmail);
			Assert.Equal(PasswordThrottle.ResetRequestsPerIp, fromOneAddress);
		}

		[Fact]
		public void Throttle_LimitsPasswordChanges_PerUser()
		{
			using var throttle = new PasswordThrottle();
			var user = Guid.NewGuid();

			Assert.Equal(PasswordThrottle.ChangesPerUser, Enumerable.Range(0, 50).Count(_ => throttle.TryAcquireChange(user, out var _)));
			Assert.False(throttle.TryAcquireChange(user, out var retryAfter));
			Assert.True(retryAfter > TimeSpan.Zero);
			Assert.True(throttle.TryAcquireChange(Guid.NewGuid(), out _));
		}

		[Fact]
		public void Queue_RefusesWhenFull()
		{
			var queue = new PasswordResetQueue();

			Assert.Equal(PasswordResetQueue.Capacity, Enumerable.Range(0, 500).Count(i => queue.TryAdd($"user{i}@test.com")));
		}

		[Theory]
		[InlineData("old password", "new password", true)]
		[InlineData("same password", "same password", false)]
		[InlineData("old password", "short", false)]
		[InlineData("", "new password", false)]
		public void ChangeValidator_ChecksBothPasswords(string current, string next, bool valid)
		{
			Assert.Equal(valid, new ChangePasswordCommandValidator().Validate(new ChangePasswordCommand(current, next)).IsValid);
		}

		private async Task AssertRefused(User user, string token)
		{
			Assert.False(await Resets().ResetAsync(token, NewPassword, CancellationToken.None));
			Assert.Equal(PasswordCheck.Success, _passwords.Check(user, OldPassword));
			Assert.Equal(0, user.GetSessionVersion());
		}

		private async Task<User> Add(string role, string email = Email)
		{
			var user = new User("Asha", email, role);
			_passwords.SetPassword(user, OldPassword);
			_db.Users.Add(user);
			await _db.SaveChangesAsync();
			return user;
		}

		private PasswordResets Resets(string frontendUrl = "https://hms.example") => new(_db, _sender,
			Options.Create(new InviteOptions { FrontendUrl = frontendUrl }), _passwords,
			new AccountStatusCache(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())), TimeProvider.System, NullLogger<AccountStatusCache>.Instance),
			_clock, NullLogger<PasswordResets>.Instance);

		private sealed class FakeClock : TimeProvider
		{
			public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

			public override DateTimeOffset GetUtcNow() => Now;
		}

		private sealed class FakeSender : IEmailSender
		{
			public bool IsConfigured { get; set; } = true;

			public List<EmailMessage> Sent { get; } = new();

			public Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken)
			{
				Sent.Add(message);
				return Task.FromResult(true);
			}

			public string LastToken() => Sent[^1].TextBody.Split("/reset-password#token=")[1].Split('\n')[0].Trim();
		}

		/// <summary>Stands in for Cosmos DB refusing a save because the document's ETag has moved on.</summary>
		private sealed class LosingSave : SaveChangesInterceptor
		{
			public bool Enabled { get; set; }

			public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
				Enabled ? throw new DbUpdateConcurrencyException("ETag mismatch") : ValueTask.FromResult(result);
		}
	}
}
