using System.Security.Claims;
using Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace AuthorizationTests
{
	public class PolicyTests
	{
		private readonly IAuthorizationService _authorization;

		public PolicyTests()
		{
			var services = new ServiceCollection();
			services.AddLogging();
			services.AddAuthorizationCore(AppPolicies.Configure);
			_authorization = services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
		}

		[Theory]
		[InlineData(AppPolicies.ManageDirectory)]
		[InlineData(AppPolicies.Impersonate)]
		[InlineData(AppPolicies.DisableAccounts)]
		public async Task AdminOnlyPolicies_AdmitAdmin_AndNoOneElse(string policy)
		{
			Assert.True(await Allowed(TestPrincipals.Admin(), policy));
			Assert.False(await Allowed(TestPrincipals.Doctor(Guid.NewGuid()), policy));
			Assert.False(await Allowed(TestPrincipals.Patient(Guid.NewGuid()), policy));
			Assert.False(await Allowed(new ClaimsPrincipal(new ClaimsIdentity()), policy));
		}

		[Fact]
		public async Task HardDelete_AdmitsNobody()
		{
			Assert.False(await Allowed(TestPrincipals.Admin(), AppPolicies.HardDelete));
			Assert.False(await Allowed(TestPrincipals.Doctor(Guid.NewGuid()), AppPolicies.HardDelete));
		}

		private async Task<bool> Allowed(ClaimsPrincipal user, string policy) =>
			(await _authorization.AuthorizeAsync(user, resource: null, policy)).Succeeded;
	}
}
