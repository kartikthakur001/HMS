using Azure.Core;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Common.Hosting
{
	/// <summary>
	/// Cosmos DB connection for the Mono host, read from the "CosmosdbSettings" section so one build runs against
	/// the local emulator (appsettings.json defaults) and a cloud account (app settings such as CosmosdbSettings__Account).
	/// </summary>
	/// <remarks>
	/// Two ways to sign in, chosen by whether <see cref="Key"/> is set:
	/// <list type="bullet">
	/// <item>Key set: the account key, as the emulator and local development use.</item>
	/// <item>Key empty: Microsoft Entra ID through <see cref="DefaultAzureCredential"/>. On App Service that is the app's
	/// managed identity, so no Cosmos secret is stored anywhere. Locally it falls back to an <c>az login</c> session.</item>
	/// </list>
	/// Entra sign-in can only read and write items. Creating the database or its containers is a control-plane action
	/// it can't take, so with no key the containers must already exist (see <see cref="UsesEntraId"/>).
	/// </remarks>
	public sealed class CosmosDbSettings
	{
		public const string SectionName = "CosmosdbSettings";

		public string Account { get; set; } = "";

		/// <summary>Account key. Leave empty to sign in with Microsoft Entra ID instead.</summary>
		public string Key { get; set; } = "";

		public string DatabaseName { get; set; } = "";

		/// <summary>
		/// Direct is the SDK default. Gateway routes through one HTTPS endpoint and opens far fewer outbound
		/// connections, which suits hosts with a low connection cap such as App Service Free (600 per instance).
		/// </summary>
		public ConnectionMode ConnectionMode { get; set; } = ConnectionMode.Direct;

		/// <summary>True when no key is configured, so the app signs in with Microsoft Entra ID.</summary>
		public bool UsesEntraId => string.IsNullOrWhiteSpace(Key);

		/// <summary>Reads and validates the section. Fails at startup instead of on the first database call.</summary>
		public static CosmosDbSettings FromConfiguration(IConfiguration configuration)
		{
			var settings = configuration.GetSection(SectionName).Get<CosmosDbSettings>()
				?? throw new InvalidOperationException($"Configuration section '{SectionName}' is missing.");

			var missing = new List<string>();
			if (string.IsNullOrWhiteSpace(settings.Account)) missing.Add(nameof(Account));
			if (string.IsNullOrWhiteSpace(settings.DatabaseName)) missing.Add(nameof(DatabaseName));
			if (missing.Count > 0)
			{
				throw new InvalidOperationException(
					$"{SectionName} is missing: {string.Join(", ", missing.Select(name => $"{SectionName}:{name}"))}.");
			}

			return settings;
		}

		/// <summary>
		/// One credential for every DbContext, so all four share a single token cache instead of each
		/// fetching its own token from the managed identity endpoint.
		/// </summary>
		private TokenCredential Credential => _credential ??= new DefaultAzureCredential();
		private TokenCredential? _credential;

		public void Apply(DbContextOptionsBuilder options)
		{
			if (UsesEntraId)
			{
				options.UseCosmos(Account, Credential, DatabaseName, cosmos => cosmos.ConnectionMode(ConnectionMode));
			}
			else
			{
				options.UseCosmos(Account, Key, DatabaseName, cosmos => cosmos.ConnectionMode(ConnectionMode));
			}
		}
	}
}
