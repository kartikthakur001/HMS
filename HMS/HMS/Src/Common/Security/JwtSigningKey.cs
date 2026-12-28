using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.IdentityModel.Tokens;

namespace Common.Security
{
	/// <summary>
	/// The one place the JWT signing key is read. It must come from a secret store: the environment variable
	/// Jwt__Key, .NET user secrets or a vault. A key written into an appsettings file is refused.
	/// </summary>
	public static class JwtSigningKey
	{
		public const string ConfigurationKey = "Jwt:Key";

		/// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
		public const int MinimumBytes = 32;

		/// <exception cref="InvalidOperationException">The key is missing, too short or in an appsettings file.</exception>
		public static SymmetricSecurityKey Load(IConfiguration configuration)
		{
			RefuseAppSettingsFiles(configuration);

			var value = configuration[ConfigurationKey];
			if (string.IsNullOrWhiteSpace(value))
			{
				throw new InvalidOperationException(
					$"{ConfigurationKey} is missing. Set the environment variable Jwt__Key, or use 'dotnet user-secrets' locally.");
			}

			var bytes = Encoding.UTF8.GetBytes(value);
			if (bytes.Length < MinimumBytes)
			{
				throw new InvalidOperationException($"{ConfigurationKey} must be at least {MinimumBytes} bytes.");
			}

			return new SymmetricSecurityKey(bytes);
		}

		// Checks every file, not only the value that wins, so an overridden key can't sit in the repository unnoticed.
		private static void RefuseAppSettingsFiles(IConfiguration configuration)
		{
			if (configuration is not IConfigurationRoot root)
			{
				return;
			}

			var file = root.Providers
				.OfType<JsonConfigurationProvider>()
				.Where(provider => Path.GetFileName(provider.Source.Path ?? string.Empty).StartsWith("appsettings", StringComparison.OrdinalIgnoreCase))
				.FirstOrDefault(provider => provider.TryGet(ConfigurationKey, out var found) && !string.IsNullOrEmpty(found));
			if (file is not null)
			{
				throw new InvalidOperationException(
					$"{ConfigurationKey} must not be stored in {file.Source.Path}. Move it to the environment or a secret store.");
			}
		}
	}
}
