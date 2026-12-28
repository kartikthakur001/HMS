using System.Net;
using AuthenticationMicroservice.Repository;
using Microsoft.Extensions.Configuration;
using Common.Hosting;

namespace AuthorizationTests
{
	public sealed class LoginThrottleTests : IDisposable
	{
		private static readonly IPAddress Attacker = IPAddress.Parse("203.0.113.7");
		private static readonly IPAddress Owner = IPAddress.Parse("198.51.100.4");

		private readonly LoginThrottle _throttle = new();

		public void Dispose() => _throttle.Dispose();

		[Fact]
		public void GuessingOneAccount_IsStopped_ButItsOwnerStillGetsInFromElsewhere()
		{
			Assert.Equal(LoginThrottle.AttemptsPerAccountAndIp, Allowed(Attacker, _ => "asha@test.com", 100));

			Assert.True(_throttle.TryAcquire(Owner, "asha@test.com", out _));
		}

		[Fact]
		public void CapitalsAndSpaces_DoNotGiveMoreAttempts()
		{
			Allowed(Attacker, _ => "asha@test.com", LoginThrottle.AttemptsPerAccountAndIp);

			Assert.False(_throttle.TryAcquire(Attacker, " Asha@Test.com ", out var retryAfter));
			Assert.True(retryAfter > TimeSpan.Zero);
		}

		[Fact]
		public void TryingManyAccountsFromOneAddress_IsStopped()
		{
			Assert.Equal(LoginThrottle.AttemptsPerIp, Allowed(Attacker, i => $"user{i}@test.com", 200));
		}

		[Theory]
		[InlineData(null)]
		[InlineData("127.0.0.1")]
		[InlineData("10.0.0.5")]
		[InlineData("172.16.0.1")]
		[InlineData("::ffff:192.168.1.1")]
		public void WhenTheRealClientAddressIsUnknown_OneCallerCannotBlockEveryone(string? proxy)
		{
			var shared = proxy is null ? null : IPAddress.Parse(proxy);

			Assert.Equal(200, Allowed(shared, i => $"user{i}@test.com", 200));
		}

		[Theory]
		[InlineData("hms-demo", null, true)]
		[InlineData("hms-demo", "true", false)]
		[InlineData(null, null, false)]
		public void ForwardedFor_IsReadOnlyOnAppService_AndOnlyOnce(string? siteName, string? hostAlreadyReadsIt, bool expected)
		{
			var configuration = new ConfigurationBuilder()
				.AddInMemoryCollection(new Dictionary<string, string?>
				{
					["WEBSITE_SITE_NAME"] = siteName,
					["FORWARDEDHEADERS_ENABLED"] = hostAlreadyReadsIt,
				})
				.Build();

			Assert.Equal(expected, AppServiceClientIp.ShouldReadForwardedFor(configuration));
		}

		private int Allowed(IPAddress? clientIp, Func<int, string> email, int attempts) =>
			Enumerable.Range(0, attempts).Count(i => _throttle.TryAcquire(clientIp, email(i), out _));
	}
}
