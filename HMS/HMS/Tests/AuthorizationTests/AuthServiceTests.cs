using System.IdentityModel.Tokens.Jwt;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AuthorizationTests
{
	public class AuthServiceTests
	{
		private const string Password = "correct horse battery";

		private readonly CosmosDbContext _db = new(new DbContextOptionsBuilder<CosmosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options);

		private readonly AuthService _auth;
		private readonly AccountStatusCache _statusCache = new(
			new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
			TimeProvider.System,
			NullLogger<AccountStatusCache>.Instance);

		public AuthServiceTests()
		{
			var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)),
				["Jwt:Issuer"] = "test-issuer",
				["Jwt:Audience"] = "test-audience",
				["Jwt:Subject"] = "test-subject",
			}).Build();

			_auth = new AuthService(_db, config, new UserPasswordService(), _statusCache, NullLogger<AuthService>.Instance);
		}

		[Fact]
		public async Task Register_StoresAHashNotThePassword_AndMakesAPatient()
		{
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);

			var user = await _db.Users.SingleAsync(u => u.Id == id);
			Assert.NotEqual(Password, user.PasswordHash);
			Assert.DoesNotContain(Password, user.PasswordHash);
			Assert.Equal(User.CurrentPasswordHashVersion, user.PasswordHashVersion);
			Assert.Equal(AppRoles.Patient, user.Role);
		}

		[Fact]
		public async Task Register_RejectsADuplicateEmail()
		{
			await _auth.RegistorUser("Asha", "asha@test.com", Password);

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.RegistorUser("Other", "asha@test.com", Password));
		}

		[Fact]
		public async Task Login_IssuesRoleAndUserClaims()
		{
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);

			var claims = Claims(await _auth.Login(new LoginRequest("asha@test.com", Password)));

			Assert.Equal(AppRoles.Patient, claims[AppClaims.Role]);
			Assert.Equal(id.ToString(), claims[AppClaims.UserId]);
			Assert.False(claims.ContainsKey(AppClaims.PatientId));
			Assert.False(claims.ContainsKey(AppClaims.ImpersonatorId));
		}

		[Fact]
		public async Task Login_RejectsAWrongPassword()
		{
			await _auth.RegistorUser("Asha", "asha@test.com", Password);

			await Assert.ThrowsAsync<InvalidCredentialsException>(() => _auth.Login(new LoginRequest("asha@test.com", "wrong password")));
		}

		[Fact]
		public async Task Login_RejectsAnUnknownEmail()
		{
			await Assert.ThrowsAsync<InvalidCredentialsException>(() => _auth.Login(new LoginRequest("nobody@test.com", Password)));
		}

		[Fact]
		public async Task Login_UpgradesALegacyPlainTextPassword()
		{
			var legacy = TestUsers.Legacy("Old", "old@test.com", Password);
			_db.Users.Add(legacy);
			await _db.SaveChangesAsync();

			var claims = Claims(await _auth.Login(new LoginRequest("old@test.com", Password)));

			var stored = await _db.Users.SingleAsync(u => u.Email == "old@test.com");
			Assert.Equal(User.CurrentPasswordHashVersion, stored.PasswordHashVersion);
			Assert.NotEqual(Password, stored.PasswordHash);
			// Legacy users had no role; they sign in as patients.
			Assert.Equal(AppRoles.Patient, claims[AppClaims.Role]);

			// The upgraded hash still accepts the same password.
			await _auth.Login(new LoginRequest("old@test.com", Password));
		}

		[Fact]
		public async Task Login_RejectsAWrongPasswordForALegacyUser_AndLeavesItUntouched()
		{
			_db.Users.Add(TestUsers.Legacy("Old", "old@test.com", Password));
			await _db.SaveChangesAsync();

			await Assert.ThrowsAsync<InvalidCredentialsException>(() => _auth.Login(new LoginRequest("old@test.com", "wrong password")));

			var stored = await _db.Users.SingleAsync(u => u.Email == "old@test.com");
			Assert.Null(stored.PasswordHashVersion);
		}

		[Fact]
		public async Task Login_RejectsADisabledAccount()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);
			await _auth.Disable(admin, id);

			var ex = await Assert.ThrowsAsync<InvalidCredentialsException>(() => _auth.Login(new LoginRequest("asha@test.com", Password)));
			Assert.Equal(InvalidCredentialsException.PublicMessage, ex.Message); // same as a wrong password
			Assert.Equal("account disabled", ex.Reason);
		}

		[Fact]
		public async Task AssignRole_LinksADoctor_AndTheNextTokenCarriesIt()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Dev", "dev@test.com", Password);
			var doctorId = Guid.NewGuid();

			await _auth.AssignRole(admin, id, AppRoles.Doctor, patientId: null, doctorId);

			var claims = Claims(await _auth.Login(new LoginRequest("dev@test.com", Password)));
			Assert.Equal(AppRoles.Doctor, claims[AppClaims.Role]);
			Assert.Equal(doctorId.ToString(), claims[AppClaims.DoctorId]);
		}

		[Fact]
		public async Task AssignRole_RefusesYourOwnAccount()
		{
			var admin = await SeedAdmin();

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.AssignRole(admin, admin, AppRoles.Doctor, null, null));
		}

		[Fact]
		public async Task AssignRole_RefusesToGrantAdmin()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.AssignRole(admin, id, AppRoles.Admin, null, null));
		}

		[Fact]
		public async Task AssignRole_RefusesChangingAnExistingDoctorOrPatient()
		{
			var admin = await SeedAdmin();
			var doctor = await _auth.RegistorUser("Dev", "dev@test.com", Password);
			await _auth.AssignRole(admin, doctor, AppRoles.Doctor, null, Guid.NewGuid());
			var patient = new User("Asha", "asha@test.com", AppRoles.Patient);
			patient.AssignRole(AppRoles.Patient, Guid.NewGuid(), doctorId: null);
			_db.Users.Add(patient);
			await _db.SaveChangesAsync();

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.AssignRole(admin, doctor, AppRoles.Patient, null, null));
			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.AssignRole(admin, doctor, AppRoles.Doctor, null, Guid.NewGuid()));
			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.AssignRole(admin, patient.Id, AppRoles.Doctor, null, Guid.NewGuid()));
		}

		[Fact]
		public async Task EnsureAdmin_CreatesOnce()
		{
			Assert.True(await _auth.EnsureAdmin("Kartik", "admin@test.com", "a long admin password"));
			Assert.False(await _auth.EnsureAdmin("Kartik", "admin@test.com", "a different password"));

			var admin = await _db.Users.SingleAsync(u => u.Email == "admin@test.com");
			Assert.Equal(AppRoles.Admin, admin.Role);

			// The second call didn't overwrite the password.
			var claims = Claims(await _auth.Login(new LoginRequest("admin@test.com", "a long admin password")));
			Assert.Equal(AppRoles.Admin, claims[AppClaims.Role]);
		}

		[Fact]
		public async Task EnsureAdmin_NeverPromotesAnExistingAccount()
		{
			await _auth.RegistorUser("Squatter", "admin@test.com", Password);

			Assert.False(await _auth.EnsureAdmin("Kartik", "admin@test.com", "a long admin password"));

			var user = await _db.Users.SingleAsync(u => u.Email == "admin@test.com");
			Assert.Equal(AppRoles.Patient, user.Role);
		}

		[Fact]
		public async Task Impersonate_IssuesATokenForTheTarget_NamingTheAdmin()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Dev", "dev@test.com", Password);
			var doctorId = Guid.NewGuid();
			await _auth.AssignRole(admin, id, AppRoles.Doctor, null, doctorId);

			var token = new JwtSecurityTokenHandler().ReadJwtToken(await _auth.Impersonate(admin, id));
			var claims = token.Claims.ToDictionary(c => c.Type, c => c.Value);

			Assert.Equal(AppRoles.Doctor, claims[AppClaims.Role]);
			Assert.Equal(id.ToString(), claims[AppClaims.UserId]);
			Assert.Equal(doctorId.ToString(), claims[AppClaims.DoctorId]);
			Assert.Equal(admin.ToString(), claims[AppClaims.ImpersonatorId]);
			Assert.True(token.ValidTo <= DateTime.UtcNow.Add(AuthService.ImpersonationTokenLifetime).AddSeconds(5));
		}

		[Fact]
		public async Task Impersonate_RefusesAnAdminTarget()
		{
			var admin = await SeedAdmin();
			_db.Users.Add(new User("Other admin", "other@test.com", AppRoles.Admin));
			await _db.SaveChangesAsync();
			var other = (await _db.Users.SingleAsync(u => u.Email == "other@test.com")).Id;

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.Impersonate(admin, other));
			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.Impersonate(admin, admin));
		}

		[Fact]
		public async Task DisableAndEnable_AreRefusedForAdmins_AndReversible()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.Disable(id, admin));
			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.Disable(admin, admin));

			var disabled = await _auth.Disable(admin, id);
			Assert.NotNull(disabled.DisabledAt);

			var enabled = await _auth.Enable(admin, id);
			Assert.Null(enabled.DisabledAt);
			await _auth.Login(new LoginRequest("asha@test.com", Password));
		}

		[Fact]
		public async Task GetUsersDisabledBefore_ReturnsOnlyThoseDisabledLongEnough()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);
			await _auth.RegistorUser("Active", "active@test.com", Password);
			await _auth.Disable(admin, id);

			Assert.Empty(await _auth.GetUsersDisabledBefore(DateTime.UtcNow.AddDays(-1)));
			var due = await _auth.GetUsersDisabledBefore(DateTime.UtcNow.AddSeconds(1));
			Assert.Equal(id, Assert.Single(due).Id);
		}

		[Fact]
		public async Task RemoveUser_RefusesAnAdmin()
		{
			var admin = await SeedAdmin();

			await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.RemoveUser(admin));
		}

		[Fact]
		public async Task GetDisabledDoctorIds_ListsOnlyDisabledLinkedDoctors()
		{
			var admin = await SeedAdmin();
			var active = await _auth.RegistorUser("Active", "active@test.com", Password);
			var off = await _auth.RegistorUser("Off", "off@test.com", Password);
			var activeDoctor = Guid.NewGuid();
			var offDoctor = Guid.NewGuid();
			await _auth.AssignRole(admin, active, AppRoles.Doctor, null, activeDoctor);
			await _auth.AssignRole(admin, off, AppRoles.Doctor, null, offDoctor);
			await _auth.Disable(admin, off);

			Assert.Equal(offDoctor, Assert.Single(await _auth.GetDisabledDoctorIds()));
		}

		[Fact]
		public async Task TokenStatus_IsRefusedRightAfterDisable_AndAcceptedAgainAfterEnable()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);
			var status = new AccountStatusService(_db, _statusCache);
			var token = Principal(await _auth.Login(new LoginRequest("asha@test.com", Password)));

			Assert.Null(await status.GetRefusalReasonAsync(token));

			await _auth.Disable(admin, id);
			Assert.Equal("account is disabled", await status.GetRefusalReasonAsync(token));

			await _auth.Enable(admin, id);
			Assert.Null(await status.GetRefusalReasonAsync(token));
		}

		[Fact]
		public async Task TokenStatus_IsRefusedAfterARoleChange_UntilTheUserSignsInAgain()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Dev", "dev@test.com", Password);
			var status = new AccountStatusService(_db, _statusCache);
			var oldToken = Principal(await _auth.Login(new LoginRequest("dev@test.com", Password)));
			Assert.Null(await status.GetRefusalReasonAsync(oldToken));

			await _auth.AssignRole(admin, id, AppRoles.Doctor, null, Guid.NewGuid());

			Assert.NotNull(await status.GetRefusalReasonAsync(oldToken));
			var newToken = Principal(await _auth.Login(new LoginRequest("dev@test.com", Password)));
			Assert.Null(await status.GetRefusalReasonAsync(newToken));
		}

		[Fact]
		public async Task TokenStatus_IsRefusedForADeletedAccount()
		{
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);
			var status = new AccountStatusService(_db, _statusCache);
			var token = Principal(await _auth.Login(new LoginRequest("asha@test.com", Password)));
			Assert.Null(await status.GetRefusalReasonAsync(token));

			await _auth.RemoveUser(id);

			Assert.Equal("account no longer exists", await status.GetRefusalReasonAsync(token));
		}

		[Fact]
		public async Task TokenStatus_AcceptsAnImpersonationTokenOnlyWhileItsAdminIsAnAdmin()
		{
			var admin = await SeedAdmin();
			var id = await _auth.RegistorUser("Asha", "asha@test.com", Password);
			var status = new AccountStatusService(_db, _statusCache);

			var impersonation = Principal(await _auth.Impersonate(admin, id));
			Assert.Null(await status.GetRefusalReasonAsync(impersonation));

			var forged = Principal(await _auth.Impersonate(admin, id), impersonatorOverride: id);
			Assert.NotNull(await status.GetRefusalReasonAsync(forged));
		}

		// Builds the principal the Mono host would see for a token: claim names as issued, "role" as the role type.
		private static System.Security.Claims.ClaimsPrincipal Principal(string token, Guid? impersonatorOverride = null)
		{
			var claims = new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
				.Where(c => impersonatorOverride is null || c.Type != AppClaims.ImpersonatorId)
				.ToList();
			if (impersonatorOverride is Guid other)
			{
				claims.Add(new System.Security.Claims.Claim(AppClaims.ImpersonatorId, other.ToString()));
			}
			return new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(claims, "Test", AppClaims.UserName, AppClaims.Role));
		}

		private async Task<Guid> SeedAdmin()
		{
			await _auth.EnsureAdmin("Kartik", "admin@test.com", "a long admin password");
			return (await _db.Users.SingleAsync(u => u.Email == "admin@test.com")).Id;
		}

		private static Dictionary<string, string> Claims(string token) =>
			new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.ToDictionary(c => c.Type, c => c.Value);
	}
}
