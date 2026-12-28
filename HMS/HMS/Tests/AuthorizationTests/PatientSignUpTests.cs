using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Reflection;
using System.Threading.RateLimiting;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Controllers;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AuthorizationTests
{
	public class PatientSignUpTests
	{
		private const string Password = "correct horse battery";

		private readonly CosmosDbContext _db = new(new DbContextOptionsBuilder<CosmosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options);

		private readonly AuthService _auth;
		private readonly FakePatientRecords _records = new();

		public PatientSignUpTests()
		{
			var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)),
				["Jwt:Issuer"] = "test-issuer",
				["Jwt:Audience"] = "test-audience",
				["Jwt:Subject"] = "test-subject",
			}).Build();

			var statusCache = new AccountStatusCache(
				new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
				TimeProvider.System,
				NullLogger<AccountStatusCache>.Instance);

			_auth = new AuthService(_db, config, new UserPasswordService(), statusCache, NullLogger<AuthService>.Instance);
		}

		// ---- Handler: record and login together ----

		[Fact]
		public async Task SignUp_CreatesAPatientRecordAndALinkedPatientLogin_AndSignsIn()
		{
			var token = await Handler().Handle(Command(), CancellationToken.None);

			var record = Assert.Single(_records.Created);
			Assert.Equal("Asha Rao", record.Value.Name);
			Assert.Equal("asha@test.com", record.Value.Email);
			Assert.Equal(Gender.female, record.Value.Gender);

			var user = await _db.Users.SingleAsync();
			Assert.Equal(AppRoles.Patient, user.Role);
			Assert.Equal(record.Key, user.PatientId);
			Assert.Null(user.DoctorId);
			Assert.Equal("asha@test.com", user.Email);
			Assert.DoesNotContain(Password, user.PasswordHash);

			var claims = Claims(token);
			Assert.Equal(AppRoles.Patient, claims[AppClaims.Role]);
			Assert.Equal(record.Key.ToString(), claims[AppClaims.PatientId]);
			Assert.Equal(user.Id.ToString(), claims[AppClaims.UserId]);
		}

		[Fact]
		public async Task SignUp_WithATakenEmail_WritesNothing_WhateverTheCase()
		{
			await _auth.RegistorUser("Existing", "asha@test.com", Password);

			await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(
				() => Handler().Handle(Command(email: "  Asha@Test.COM "), CancellationToken.None));

			Assert.Empty(_records.Created);
			Assert.Equal(1, await _db.Users.CountAsync());
		}

		[Fact]
		public async Task SignUp_RemovesTheRecord_WhenTheLoginCantBeCreated()
		{
			// The email is free at the first check but taken by the time the login is written (two sign-ups racing).
			var auth = new Mock<IAuth>();
			auth.Setup(a => a.IsEmailRegistered(It.IsAny<string>())).ReturnsAsync(false);
			auth.Setup(a => a.RegisterLinkedPatient(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>()))
				.ThrowsAsync(new EmailAlreadyRegisteredException());

			var handler = new RegisterPatientCommandHandler(auth.Object, _records, NullLogger<RegisterPatientCommandHandler>.Instance);

			await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => handler.Handle(Command(), CancellationToken.None));

			Assert.Single(_records.Deleted);
			Assert.Empty(_records.Created);
		}

		[Fact]
		public async Task SignUp_StillReportsTheOriginalError_WhenTheCleanUpFails()
		{
			var auth = new Mock<IAuth>();
			auth.Setup(a => a.IsEmailRegistered(It.IsAny<string>())).ReturnsAsync(false);
			auth.Setup(a => a.RegisterLinkedPatient(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>()))
				.ThrowsAsync(new InvalidOperationException("Cosmos DB unavailable"));
			_records.FailDeletes = true;

			var handler = new RegisterPatientCommandHandler(auth.Object, _records, NullLogger<RegisterPatientCommandHandler>.Instance);

			var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(Command(), CancellationToken.None));
			Assert.Equal("Cosmos DB unavailable", ex.Message);
		}

		// ---- AuthService ----

		[Fact]
		public async Task RegisterLinkedPatient_RejectsADuplicateEmail_CaseInsensitively()
		{
			await _auth.RegisterLinkedPatient("Asha", "asha@test.com", Password, Guid.NewGuid());

			await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(
				() => _auth.RegisterLinkedPatient("Other", "ASHA@test.com", Password, Guid.NewGuid()));
		}

		[Fact]
		public async Task Login_MatchesTheEmailCaseInsensitively()
		{
			await _auth.RegisterLinkedPatient("Asha", "Asha@Test.com", Password, Guid.NewGuid());

			var token = await _auth.Login(new LoginRequest("ASHA@test.COM", Password));

			Assert.Equal(AppRoles.Patient, Claims(token)[AppClaims.Role]);
		}

		[Fact]
		public async Task SignUpCommand_HasNoWayToChooseARole()
		{
			Assert.Null(typeof(RegisterPatientCommand).GetProperty("Role", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase));

			// Extra JSON fields such as "role": "Admin" are ignored by binding; the login is a Patient regardless.
			var token = await Handler().Handle(Command(), CancellationToken.None);
			Assert.Equal(AppRoles.Patient, Claims(token)[AppClaims.Role]);
		}

		// ---- Validator ----

		[Fact]
		public void Validator_AcceptsAGoodSignUp()
		{
			Assert.True(Validator().Validate(Command()).IsValid);
		}

		[Theory]
		[InlineData("short")]
		[InlineData("")]
		public void Validator_EnforcesTheExistingPasswordRules(string password)
		{
			Assert.False(Validator().Validate(Command(password: password)).IsValid);
		}

		[Fact]
		public void Validator_RefusesAPasswordOver128Characters()
		{
			Assert.False(Validator().Validate(Command(password: new string('p', 129))).IsValid);
		}

		[Theory]
		[InlineData("1")]
		[InlineData("7")]
		[InlineData("other")]
		[InlineData("")]
		public void Validator_RefusesAnythingButTheGenderNames(string gender)
		{
			Assert.False(Validator().Validate(Command(gender: gender)).IsValid);
		}

		[Theory]
		[InlineData("MALE")]
		[InlineData("female")]
		public void Validator_AcceptsGenderNamesInAnyCase(string gender)
		{
			Assert.True(Validator().Validate(Command(gender: gender)).IsValid);
		}

		[Fact]
		public void Validator_RefusesAFutureOrMissingDateOfBirth()
		{
			Assert.False(Validator().Validate(Command(dateOfBirth: new DateOnly(2027, 1, 1))).IsValid);
			// "dateOfBirth: default" would be a null DateOnly? and fall back to the helper's date, so set it directly.
			var missing = new RegisterPatientCommand { Name = "Asha", Email = "asha@test.com", Password = Password, Gender = "female", ContactNumber = "7018000000" };
			Assert.False(Validator().Validate(missing).IsValid);
			Assert.False(Validator().Validate(Command(dateOfBirth: new DateOnly(1890, 1, 1))).IsValid);
		}

		[Theory]
		[InlineData("12345")]
		[InlineData("phone-number")]
		public void Validator_RefusesABadPhoneNumber(string phone)
		{
			Assert.False(Validator().Validate(Command(phone: phone)).IsValid);
		}

		[Fact]
		public void Validator_HandlesAMissingNameWithoutThrowing()
		{
			var command = new RegisterPatientCommand { Name = null!, Email = "a@test.com", Password = Password, DateOfBirth = new DateOnly(1998, 3, 13), Gender = "male", ContactNumber = "7018000000" };

			Assert.False(Validator().Validate(command).IsValid);
		}

		[Fact]
		public void Validator_RefusesANameTheRecordCouldntStore()
		{
			Assert.False(Validator().Validate(Command(name: new string('a', RegisterPatientCommandValidator.MaxNameLength + 1))).IsValid);
		}

		// ---- Controller ----

		[Fact]
		public async Task Endpoint_AnswersATakenEmailWith409_AndTheGenericMessage()
		{
			var mediator = new Mock<IMediator>();
			mediator.Setup(m => m.Send(It.IsAny<RegisterPatientCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new EmailAlreadyRegisteredException());
			var controller = new AuthController(mediator.Object, new LoginThrottle(), NullLogger<AuthController>.Instance);

			var result = await controller.SignUpPatientAsync(Command());

			var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
			var problem = Assert.IsType<ProblemDetails>(conflict.Value);
			Assert.Equal(EmailAlreadyRegisteredException.PublicMessage, problem.Title);
			Assert.DoesNotContain("asha", problem.Title, StringComparison.OrdinalIgnoreCase);
		}

		[Fact]
		public async Task Endpoint_ReturnsTheTokenOnSuccess()
		{
			var mediator = new Mock<IMediator>();
			mediator.Setup(m => m.Send(It.IsAny<RegisterPatientCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync("jwt");

			var result = await new AuthController(mediator.Object, new LoginThrottle(), NullLogger<AuthController>.Instance).SignUpPatientAsync(Command());

			Assert.Equal("jwt", result.Value);
		}

		[Theory]
		[InlineData(nameof(AuthController.SignUpPatientAsync))]
		[InlineData(nameof(AuthController.RegistorUserAsync))]
		public void AnonymousSignUpEndpoints_AreRateLimited(string action)
		{
			var attribute = typeof(AuthController).GetMethod(action)!.GetCustomAttribute<EnableRateLimitingAttribute>();

			Assert.NotNull(attribute);
			Assert.Equal(SignUpRateLimit.PolicyName, attribute.PolicyName);
		}

		// ---- Rate limit ----

		[Fact]
		public void RateLimit_AllowsFiveSignUpsPerIp_ThenRefuses()
		{
			using var limiter = PartitionedRateLimiter.Create<HttpContext, string>(SignUpRateLimit.GetPartition);
			var caller = Anonymous("203.0.113.7");

			for (var i = 0; i < SignUpRateLimit.PermitsPerWindow; i++)
			{
				Assert.True(limiter.AttemptAcquire(caller).IsAcquired);
			}

			using var refused = limiter.AttemptAcquire(caller);
			Assert.False(refused.IsAcquired);
			Assert.True(refused.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter));
			Assert.True(retryAfter > TimeSpan.Zero);

			// A different IP has its own allowance.
			Assert.True(limiter.AttemptAcquire(Anonymous("198.51.100.2")).IsAcquired);
		}

		[Fact]
		public void RateLimit_DoesNotLimitTheAdmin()
		{
			using var limiter = PartitionedRateLimiter.Create<HttpContext, string>(SignUpRateLimit.GetPartition);
			var admin = new DefaultHttpContext { User = TestPrincipals.Admin() };
			admin.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.7");

			for (var i = 0; i < SignUpRateLimit.PermitsPerWindow * 4; i++)
			{
				Assert.True(limiter.AttemptAcquire(admin).IsAcquired);
			}
		}

		[Fact]
		public void RateLimit_TreatsAPatientTokenLikeAnyOtherCaller()
		{
			using var limiter = PartitionedRateLimiter.Create<HttpContext, string>(SignUpRateLimit.GetPartition);
			var patient = new DefaultHttpContext { User = TestPrincipals.Patient(Guid.NewGuid()) };
			patient.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");

			for (var i = 0; i < SignUpRateLimit.PermitsPerWindow; i++)
			{
				limiter.AttemptAcquire(patient);
			}

			Assert.False(limiter.AttemptAcquire(patient).IsAcquired);
		}

		// ---- Helpers ----

		private RegisterPatientCommandHandler Handler() =>
			new(_auth, _records, NullLogger<RegisterPatientCommandHandler>.Instance);

		private static RegisterPatientCommandValidator Validator() =>
			new(new FixedClock(new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero)));

		private static RegisterPatientCommand Command(
			string name = "Asha Rao",
			string email = "asha@test.com",
			string password = Password,
			DateOnly? dateOfBirth = null,
			string gender = "female",
			string phone = "701-800-0000") => new()
		{
			Name = name,
			Email = email,
			Password = password,
			DateOfBirth = dateOfBirth ?? new DateOnly(1998, 3, 13),
			Gender = gender,
			ContactNumber = phone,
		};

		private static DefaultHttpContext Anonymous(string ip)
		{
			var context = new DefaultHttpContext();
			context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
			return context;
		}

		private static Dictionary<string, string> Claims(string token) =>
			new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
				.GroupBy(c => c.Type)
				.ToDictionary(g => g.Key, g => g.First().Value);

		private sealed class FixedClock(DateTimeOffset now) : TimeProvider
		{
			public override DateTimeOffset GetUtcNow() => now;
		}

		private sealed class FakePatientRecords : IPatientRecordWriter
		{
			public Dictionary<Guid, NewPatientRecord> Created { get; } = new();

			public List<Guid> Deleted { get; } = new();

			public bool FailDeletes { get; set; }

			public Task<Guid> CreateAsync(NewPatientRecord record, CancellationToken cancellationToken)
			{
				var id = Guid.NewGuid();
				Created[id] = record;
				return Task.FromResult(id);
			}

			public Task DeleteAsync(Guid patientId, CancellationToken cancellationToken)
			{
				if (FailDeletes)
				{
					throw new InvalidOperationException("delete failed");
				}

				Created.Remove(patientId);
				Deleted.Add(patientId);
				return Task.CompletedTask;
			}
		}
	}
}
