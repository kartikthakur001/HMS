using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Invites;
using AuthenticationMicroservice.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AuthorizationTests
{
	public class DoctorInvitesTests
	{
		private const string Password = "correct horse battery";
		private const string Email = "dr.ananya.rao@city-care-hospital.example";

		private readonly CosmosDbContext _db = new(new DbContextOptionsBuilder<CosmosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options);

		private readonly FakeSender _sender = new();
		private readonly FakeClock _clock = new();
		private readonly AuthService _auth;

		public DoctorInvitesTests()
		{
			var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)),
				["Jwt:Subject"] = "test-subject",
			}).Build();
			var cache = new AccountStatusCache(
				new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
				TimeProvider.System,
				NullLogger<AccountStatusCache>.Instance);

			_auth = new AuthService(_db, config, new UserPasswordService(), cache, NullLogger<AuthService>.Instance);
		}

		[Fact]
		public async Task Invite_CreatesADoctorLoginThatCannotSignInYet_AndStoresOnlyAHash()
		{
			var doctorId = Guid.NewGuid();

			var result = await Invites().InviteAsync(doctorId, "Dr. Rao", Email, CancellationToken.None);

			Assert.True(result.EmailSent);
			var user = await _db.Users.SingleAsync();
			Assert.Equal(doctorId, user.DoctorId);
			Assert.True(user.IsInvitePending);
			Assert.Equal(InviteToken.Hash(_sender.LastToken()), user.InviteTokenHash);
			await Assert.ThrowsAsync<InvalidCredentialsException>(() => _auth.Login(new LoginRequest(Email, Password)));
		}

		[Fact]
		public async Task Accept_SetsThePassword_AndTheLinkWorksOnce()
		{
			await Invites().InviteAsync(Guid.NewGuid(), "Dr. Rao", Email, CancellationToken.None);
			var token = _sender.LastToken();

			Assert.True(await Invites().AcceptAsync(token, Password, CancellationToken.None));

			await _auth.Login(new LoginRequest(Email, Password));
			Assert.False(await Invites().AcceptAsync(token, "another password", CancellationToken.None));
		}

		[Fact]
		public async Task Accept_RefusesAnExpiredLink()
		{
			await Invites().InviteAsync(Guid.NewGuid(), "Dr. Rao", Email, CancellationToken.None);

			_clock.Now += DoctorInvites.LinkLifetime;

			Assert.False(await Invites().AcceptAsync(_sender.LastToken(), Password, CancellationToken.None));
		}

		[Theory]
		[InlineData("")]
		[InlineData("not-a-token")]
		[InlineData("00000000000000000000000000000000.secret")]
		public async Task Accept_RefusesAMadeUpToken(string token)
		{
			Assert.False(await Invites().AcceptAsync(token, Password, CancellationToken.None));
		}

		[Fact]
		public async Task Resend_VoidsTheOldLink()
		{
			var result = await Invites().InviteAsync(Guid.NewGuid(), "Dr. Rao", Email, CancellationToken.None);
			var first = _sender.LastToken();

			await Invites().ResendAsync(result.UserId, CancellationToken.None);

			Assert.False(await Invites().AcceptAsync(first, Password, CancellationToken.None));
			Assert.True(await Invites().AcceptAsync(_sender.LastToken(), Password, CancellationToken.None));
		}

		[Fact]
		public async Task Invite_AgainWithANewEmail_MovesThePendingLogin()
		{
			var doctorId = Guid.NewGuid();
			await Invites().InviteAsync(doctorId, "Dr. Rao", "typo@test.com", CancellationToken.None);
			var first = _sender.LastToken();

			await Invites().InviteAsync(doctorId, "Dr. Rao", Email, CancellationToken.None);

			Assert.Equal(Email, (await _db.Users.SingleAsync()).Email);
			Assert.False(await Invites().AcceptAsync(first, Password, CancellationToken.None));
		}

		[Fact]
		public async Task Invite_IsRefused_ForATakenEmail_OrADoctorWithAPassword()
		{
			var doctorId = Guid.NewGuid();
			await _auth.RegistorUser("Asha", "asha@test.com", Password);

			await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => Invites().InviteAsync(doctorId, "Dr. Rao", "Asha@test.com", CancellationToken.None));

			await Invites().InviteAsync(doctorId, "Dr. Rao", Email, CancellationToken.None);
			await Invites().AcceptAsync(_sender.LastToken(), Password, CancellationToken.None);
			await Assert.ThrowsAsync<InvalidOperationException>(() => Invites().InviteAsync(doctorId, "Dr. Rao", "new@test.com", CancellationToken.None));
		}

		[Fact]
		public async Task WithoutEmailSettings_TheLoginIsCreated_AndTheAdminIsTold()
		{
			_sender.IsConfigured = false;

			var result = await Invites().InviteAsync(Guid.NewGuid(), "Dr. Rao", Email, CancellationToken.None);

			Assert.False(result.EmailSent);
			Assert.Equal(DoctorInvites.NotConfiguredProblem, result.Problem);
			Assert.True((await _db.Users.SingleAsync()).IsInvitePending);
			Assert.Empty(_sender.Sent);
		}

		[Fact]
		public async Task AFailedSend_IsReported()
		{
			_sender.Succeeds = false;

			var result = await Invites().InviteAsync(Guid.NewGuid(), "Dr. Rao", Email, CancellationToken.None);

			Assert.False(result.EmailSent);
			Assert.Equal(DoctorInvites.SendFailedProblem, result.Problem);
		}

		[Theory]
		[InlineData("https://hms.example", true)]
		[InlineData("http://localhost:5173", true)]
		[InlineData("http://hms.example", false)]
		[InlineData("", false)]
		public void SetPasswordPage_NeedsHttps(string frontendUrl, bool usable)
		{
			Assert.Equal(usable, new InviteOptions { FrontendUrl = frontendUrl }.SetPasswordPage() is not null);
		}

		private DoctorInvites Invites() => new(_db, _auth, _sender,
			Options.Create(new InviteOptions { FrontendUrl = "https://hms.example" }),
			new UserPasswordService(), _clock, NullLogger<DoctorInvites>.Instance);

		private sealed class FakeClock : TimeProvider
		{
			public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

			public override DateTimeOffset GetUtcNow() => Now;
		}

		private sealed class FakeSender : IEmailSender
		{
			public bool IsConfigured { get; set; } = true;

			public bool Succeeds { get; set; } = true;

			public List<EmailMessage> Sent { get; } = new();

			public Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken)
			{
				Sent.Add(message);
				return Task.FromResult(Succeeds);
			}

			public string LastToken() => Sent[^1].TextBody.Split("#token=")[1].Split('\n')[0].Trim();
		}
	}
}
