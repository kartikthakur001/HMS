using AppointmentMicroservice.Interfaces;
using AuthenticationMicroservice.Interfaces;
using Common.Caching;
using DoctorClient;
using DoctorClient.Interfaces;
using DoctorMicroservice.Interfaces;
using PatientMicroservice.Interfaces;
using PatientMicroservice.Queries;

namespace Mono.DependencyInjection
{
	public static class ServiceRegistrationExtensions
	{

		public static IServiceCollection AddAppointmentService(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(AppointmentMicroservice.Entities.MappingProfile));
			services.AddHttpClient("DoctorMicroservice", client =>
            {
           client.BaseAddress = new Uri("https://localhost:7041/");
           client.Timeout = TimeSpan.FromSeconds(30);
           client.DefaultRequestHeaders.Add("Accept", "application/json");
            }); 
			services.AddStackExchangeRedisCache(options =>
			{
				options.Configuration = "localhost:6379"; // Connection string for Redis
				options.InstanceName = "SampleInstance"; // Optional instance name
			});
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AppointmentRepository).Assembly));
			services.AddScoped<IAppointmentRepository, AppointmentRepository>();
			services.AddHttpClient<IDoctorServiceClient, DoctorServiceClient>();
			services.AddScoped<AppointmentMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddControllers().AddApplicationPart(typeof(AppointmentMicroservice.Controllers.AppointmentController).Assembly);
			return services;
		}

		// Extension method to register services from AuthService
		public static IServiceCollection AddAuthService(this IServiceCollection services)
		{
			services.AddScoped<IAuth, AuthService>();
			services.AddScoped<AuthenticationMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AuthService).Assembly));
			services.AddControllers().AddApplicationPart(typeof(AuthenticationMicroservice.Controllers.AuthController).Assembly);

			return services;
		}

		public static IServiceCollection AddDoctorService(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(DoctorMicroservice.Entities.MappingProfile));
			services.AddHttpClient();
			services.AddStackExchangeRedisCache(options =>
			{
				options.Configuration = "localhost:6379"; // Connection string for Redis
				options.InstanceName = "SampleInstance"; // Optional instance name
			});
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DoctorRepository).Assembly));
			services.AddScoped<IDoctorRepository, DoctorRepository>();
			services.AddScoped<DoctorMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddControllers().AddApplicationPart(typeof(DoctorMicroservice.Controllers.DoctorController).Assembly);

			return services;
		}

		public static IServiceCollection AddPatientService(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(PatientMicroservice.Entities.MappingProfile));
			services.AddHttpClient();
			services.AddStackExchangeRedisCache(options =>
			{
				options.Configuration = "localhost:6379"; // Connection string for Redis
				options.InstanceName = "SampleInstance"; // Optional instance name
			});
			services.AddScoped<ICacheService, CacheService>();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PatientRepository).Assembly));
			services.AddScoped<IPatientRepository, PatientRepository>();
			services.AddScoped<PatientMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddControllers().AddApplicationPart(typeof(PatientMicroservice.Controllers.PatientController).Assembly);
			services.AddTransient<GetAllPatientsQueryHandler>();

			return services;
		}

		public static IServiceCollection AddApiService(this IServiceCollection services,ApiServiceSettings serviceSettings)
        {
			services.AddHttpClient<IDoctorServiceClient, DoctorServiceClient>("DoctorServiceClient", client =>
             {
               client.BaseAddress = serviceSettings.GetBaseUri(serviceSettings.Apis.Keys.First());
             });
			 return services;
        }

	}
}

