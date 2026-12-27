using Common.Hosting;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;

namespace Mono.DependencyInjection
{
	/// <summary>
	/// Makes sure every container the four services use exists before the app takes requests.
	/// With an account key it creates them. With Microsoft Entra ID it can't (creating containers is a control-plane
	/// action that data-plane roles don't grant), so it checks they exist and names the missing ones.
	/// </summary>
	public class DbStarterService : IHostedService
	{
		private readonly IServiceProvider _serviceProvider;
		private readonly CosmosDbSettings _settings;

		public DbStarterService(IServiceProvider serviceProvider, CosmosDbSettings settings)
		{
			_serviceProvider = serviceProvider;
			_settings = settings;
		}

		public async Task StartAsync(CancellationToken cancellationToken)
		{
			using var scope = _serviceProvider.CreateScope();

			DbContext[] contexts =
			[
				scope.ServiceProvider.GetRequiredService<AppointmentMicroservice.Entities.CosmosDbContext>(),
				scope.ServiceProvider.GetRequiredService<DoctorMicroservice.Entities.CosmosDbContext>(),
				scope.ServiceProvider.GetRequiredService<PatientMicroservice.Entities.CosmosDbContext>(),
				scope.ServiceProvider.GetRequiredService<AuthenticationMicroservice.Entities.CosmosDbContext>(),
			];

			if (!_settings.UsesEntraId)
			{
				foreach (var context in contexts)
				{
					await context.Database.EnsureCreatedAsync(cancellationToken);
				}
				return;
			}

			var database = contexts[0].Database.GetCosmosClient().GetDatabase(_settings.DatabaseName);
			var missing = new List<string>();
			foreach (var container in CosmosContainers.Names(contexts))
			{
				try
				{
					await database.GetContainer(container).ReadContainerAsync(cancellationToken: cancellationToken);
				}
				catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
				{
					missing.Add(container);
				}
			}

			if (missing.Count > 0)
			{
				throw new InvalidOperationException(
					$"Cosmos DB database '{_settings.DatabaseName}' is missing containers: {string.Join(", ", missing)}. " +
					"Signing in with Microsoft Entra ID can't create them. Create each one in Data Explorer with " +
					$"partition key {CosmosContainers.DefaultPartitionKeyPath}, or set {CosmosDbSettings.SectionName}:Key for one start.");
			}
		}

		public Task StopAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}
	}
}
