using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Common.Hosting
{
	/// <summary>
	/// Cosmos DB connection for the Mono host, read from the "CosmosdbSettings" section so one build runs against
	/// the local emulator (appsettings.json defaults) and a cloud account (app settings such as CosmosdbSettings__Key).
	/// </summary>
	public sealed class CosmosDbSettings
	{
		public const string SectionName = "CosmosdbSettings";

		public string Account { get; set; } = "";

		public string Key { get; set; } = "";

		public string DatabaseName { get; set; } = "";

		/// <summary>
		/// Direct is the SDK default. Gateway routes through one HTTPS endpoint and opens far fewer outbound
		/// connections, which suits hosts with a low connection cap such as App Service Free (600 per instance).
		/// </summary>
		public ConnectionMode ConnectionMode { get; set; } = ConnectionMode.Direct;

		/// <summary>Reads and validates the section. Fails at startup instead of on the first database call.</summary>
		public static CosmosDbSettings FromConfiguration(IConfiguration configuration)
		{
			var settings = configuration.GetSection(SectionName).Get<CosmosDbSettings>()
				?? throw new InvalidOperationException($"Configuration section '{SectionName}' is missing.");

			var missing = new List<string>();
			if (string.IsNullOrWhiteSpace(settings.Account)) missing.Add(nameof(Account));
			if (string.IsNullOrWhiteSpace(settings.Key)) missing.Add(nameof(Key));
			if (string.IsNullOrWhiteSpace(settings.DatabaseName)) missing.Add(nameof(DatabaseName));
			if (missing.Count > 0)
			{
				throw new InvalidOperationException(
					$"{SectionName} is missing: {string.Join(", ", missing.Select(name => $"{SectionName}:{name}"))}.");
			}

			return settings;
		}

		public void Apply(DbContextOptionsBuilder options) =>
			options.UseCosmos(Account, Key, DatabaseName, cosmos => cosmos.ConnectionMode(ConnectionMode));
	}
}
