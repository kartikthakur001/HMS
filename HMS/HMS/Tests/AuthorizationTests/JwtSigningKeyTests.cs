using System.Security.Cryptography;
using Common.Security;
using Microsoft.Extensions.Configuration;

namespace AuthorizationTests
{
	public class JwtSigningKeyTests
	{
		private static string NewKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

		[Fact]
		public void FromSecret_WithALongEnoughSecret_ReturnsTheKey()
		{
			var secret = NewKey();

			Assert.Equal(secret.Length, JwtSigningKey.FromSecret(secret).Key.Length);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("too-short")]
		public void FromSecret_WithNoUsableSecret_Fails(string? secret)
		{
			Assert.Throws<InvalidOperationException>(() => JwtSigningKey.FromSecret(secret));
		}

		[Fact]
		public void Load_WithAKeyInAnAppSettingsFile_FailsEvenWhenOverridden_AndNeverPrintsIt()
		{
			var inFile = NewKey();
			var folder = Directory.CreateTempSubdirectory();
			try
			{
				File.WriteAllText(Path.Combine(folder.FullName, "appsettings.json"), $$"""{ "Jwt": { "Key": "{{inFile}}" } }""");
				var configuration = new ConfigurationBuilder()
					.SetBasePath(folder.FullName)
					.AddJsonFile("appsettings.json")
					.AddInMemoryCollection(new Dictionary<string, string?> { [JwtSigningKey.ConfigurationKey] = NewKey() })
					.Build();

				var error = Assert.Throws<InvalidOperationException>(() => JwtSigningKey.Load(configuration));

				Assert.Contains("appsettings.json", error.Message);
				Assert.DoesNotContain(inFile, error.Message);
			}
			finally
			{
				folder.Delete(recursive: true);
			}
		}
	}
}
