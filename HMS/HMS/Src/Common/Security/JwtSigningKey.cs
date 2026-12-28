using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.IdentityModel.Tokens;

namespace Common.Security
{
	/// <summary>
	/// The one place the JWT signing key is read. It comes only from the environment variable Jwt__Key, which on
	/// App Service is an app setting (and can be a Key Vault reference). A key in an appsettings file is refused.
	/// </summary>
	public static class JwtSigningKey
	{
		public const string ConfigurationKey = "Jwt:Key";

		public const string EnvironmentVariable = "Jwt__Key";

		/// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
		public const int MinimumBytes = 32;

		/// <exception cref="InvalidOperationException">The key is missing, too short or in an appsettings file.</exception>
		public static SymmetricSecurityKey Load(IConfiguration configuration)
		{
			RefuseAppSettingsFiles(configuration);
			return FromSecret(Environment.GetEnvironmentVariable(EnvironmentVariable));
		}

		/// <exception cref="InvalidOperationException">The secret is missing or too short.</exception>
		public static SymmetricSecurityKey FromSecret(string? secret)
		{
			if (string.IsNullOrWhiteSpace(secret))
			{
				throw new InvalidOperationException($"The JWT signing key is missing. Set the environment variable {EnvironmentVariable}.");
			}

			var bytes = Encoding.UTF8.GetBytes(secret);
			if (bytes.Length < MinimumBytes)
			{
				throw new InvalidOperationException($"{EnvironmentVariable} must be at least {MinimumBytes} bytes.");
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
