using Common.Hosting;
using Microsoft.Extensions.Configuration;

namespace AuthorizationTests
{
	/// <summary>
	/// Guards the Mono host's checked-in settings files. App Service runs as Production and reads only appsettings.json,
	/// so a key there would make the cloud app sign in to Cosmos DB with the emulator key and fail with 401.
	/// </summary>
	public class MonoAppSettingsTests
	{
		[Fact]
		public void Production_HasNoCosmosKey_SoTheCloudAppSignsInWithEntraId()
		{
			var settings = Load(includeDevelopment: false);

			Assert.True(settings.UsesEntraId);
		}

		[Fact]
		public void Development_KeepsTheEmulatorKey_SoLocalRunsStillWork()
		{
			var settings = Load(includeDevelopment: true);

			Assert.False(settings.UsesEntraId);
		}

		private static CosmosDbSettings Load(bool includeDevelopment)
		{
			var monoDirectory = FindMonoDirectory();
			var builder = new ConfigurationBuilder().AddJsonFile(Path.Combine(monoDirectory, "appsettings.json"));
			if (includeDevelopment)
			{
				builder.AddJsonFile(Path.Combine(monoDirectory, "appsettings.Development.json"));
			}
			return CosmosDbSettings.FromConfiguration(builder.Build());
		}

		// Walks up from the test output folder to the source tree, so the test reads the files that get deployed.
		private static string FindMonoDirectory()
		{
			for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
			{
				var candidate = Path.Combine(directory.FullName, "Src", "Services", "Mono");
				if (File.Exists(Path.Combine(candidate, "appsettings.json")))
				{
					return candidate;
				}
			}
			throw new DirectoryNotFoundException("Could not find Src/Services/Mono above the test output folder.");
		}
	}
}
