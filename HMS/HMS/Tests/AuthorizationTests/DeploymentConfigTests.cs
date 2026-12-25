using Common.Hosting;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AuthorizationTests
{
	/// <summary>Configuration that a cloud deployment depends on: the Cosmos DB connection and the frontend CORS policy.</summary>
	public class DeploymentConfigTests
	{
		// The Cosmos DB emulator's published well-known key; any valid base64 key works since nothing connects.
		private const string EmulatorKey = "C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==";
		private const string CloudAccount = "https://hms-demo.documents.azure.com:443/";

		[Fact]
		public void CosmosSettings_ComeFromConfiguration_NotFromTheEmulatorDefaultsInCode()
		{
			var settings = CosmosDbSettings.FromConfiguration(Config(new()
			{
				["CosmosdbSettings:Account"] = CloudAccount,
				["CosmosdbSettings:Key"] = EmulatorKey,
				["CosmosdbSettings:DatabaseName"] = "HMS",
				["CosmosdbSettings:ConnectionMode"] = "Gateway",
			}));

			var builder = new DbContextOptionsBuilder<DoctorMicroservice.Entities.CosmosDbContext>();
			settings.Apply(builder);
			using var context = new DoctorMicroservice.Entities.CosmosDbContext(builder.Options);
			var client = context.Database.GetCosmosClient();

			Assert.Equal(new Uri(CloudAccount), client.Endpoint);
			Assert.Equal(ConnectionMode.Gateway, client.ClientOptions.ConnectionMode);
		}

		[Fact]
		public void CosmosSettings_DefaultToDirectMode()
		{
			var settings = CosmosDbSettings.FromConfiguration(Config(new()
			{
				["CosmosdbSettings:Account"] = CloudAccount,
				["CosmosdbSettings:Key"] = EmulatorKey,
				["CosmosdbSettings:DatabaseName"] = "HMS",
			}));

			Assert.Equal(ConnectionMode.Direct, settings.ConnectionMode);
		}

		[Fact]
		public void CosmosSettings_MissingValues_FailAtStartup_NamingTheSettings()
		{
			var error = Assert.Throws<InvalidOperationException>(() => CosmosDbSettings.FromConfiguration(Config(new()
			{
				["CosmosdbSettings:Account"] = CloudAccount,
			})));

			Assert.Contains("CosmosdbSettings:Key", error.Message);
			Assert.Contains("CosmosdbSettings:DatabaseName", error.Message);
			Assert.DoesNotContain(CloudAccount, error.Message);
		}

		[Fact]
		public void Cors_ReadsArrayEntries_TrimsTrailingSlashes_AndDropsBlanks()
		{
			var origins = FrontendCors.ReadAllowedOrigins(Config(new()
			{
				["Cors:AllowedOrigins:0"] = "https://hms-demo.pages.dev/",
				["Cors:AllowedOrigins:1"] = " ",
				["Cors:AllowedOrigins:2"] = "http://localhost:5173",
			}));

			Assert.Equal(new[] { "https://hms-demo.pages.dev", "http://localhost:5173" }, origins);
		}

		[Fact]
		public void Cors_ReadsACommaSeparatedValue()
		{
			var origins = FrontendCors.ReadAllowedOrigins(Config(new()
			{
				["Cors:AllowedOrigins"] = "https://hms-demo.pages.dev, https://preview.hms-demo.pages.dev",
			}));

			Assert.Equal(new[] { "https://hms-demo.pages.dev", "https://preview.hms-demo.pages.dev" }, origins);
		}

		[Fact]
		public void Cors_WithNoOrigins_RegistersNoPolicy()
		{
			var services = new ServiceCollection();

			var enabled = services.AddFrontendCors(Config(new()));

			Assert.False(enabled);
			Assert.DoesNotContain(services, d => d.ServiceType == typeof(ICorsService));
		}

		[Fact]
		public async Task Cors_AllowsOnlyTheConfiguredOrigin()
		{
			var services = new ServiceCollection();
			var enabled = services.AddFrontendCors(Config(new() { ["Cors:AllowedOrigins:0"] = "https://hms-demo.pages.dev" }));

			using var provider = services.BuildServiceProvider();
			var policy = await provider.GetRequiredService<ICorsPolicyProvider>().GetPolicyAsync(new DefaultHttpContext(), null);

			Assert.True(enabled);
			Assert.NotNull(policy);
			Assert.True(policy.IsOriginAllowed("https://hms-demo.pages.dev"));
			Assert.False(policy.IsOriginAllowed("https://evil.example"));
			Assert.False(policy.SupportsCredentials);
		}

		private static IConfiguration Config(Dictionary<string, string?> values) =>
			new ConfigurationBuilder().AddInMemoryCollection(values).Build();
	}
}
