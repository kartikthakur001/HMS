namespace Mono.DependencyInjection
{
	public class DbInitializerService:IHostedService
	{
		/// <summary>
		/// code should be formatted and also readable.
		/// </summary>
			private readonly IServiceProvider _serviceProvider;

			public DbInitializerService(IServiceProvider serviceProvider)
			{
				_serviceProvider = serviceProvider;
			}

			public async Task StartAsync(CancellationToken cancellationToken)
			{
				using var scope = _serviceProvider.CreateScope();

				var appointmentContext = scope.ServiceProvider.GetRequiredService<AppointmentMicroservice.Entities.CosmosDbContext>();
			    var doctorContext = scope.ServiceProvider.GetRequiredService<DoctorMicroservice.Entities.CosmosDbContext>();
			    var patientContext = scope.ServiceProvider.GetRequiredService<PatientMicroservice.Entities.CosmosDbContext>();
			    var authContext = scope.ServiceProvider.GetRequiredService<AuthenticationMicroservice.Entities.CosmosDbContext>();

			    await appointmentContext.Database.EnsureCreatedAsync(cancellationToken);
			    await doctorContext.Database.EnsureCreatedAsync(cancellationToken);
			    await patientContext.Database.EnsureCreatedAsync(cancellationToken);
			    await authContext.Database.EnsureCreatedAsync(cancellationToken);
		}
           
			public Task StopAsync(CancellationToken cancellationToken)
			{
				return Task.CompletedTask;
			}
    }
}
