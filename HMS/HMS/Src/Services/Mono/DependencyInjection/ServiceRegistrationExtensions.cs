using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Interfaces;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Interfaces;
using Common.APIService;
using Common.Caching;
using DoctorClient;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Interfaces;
using FluentValidation;
using FluentValidation.AspNetCore;
using PatientClient;
using PatientMicroservice.Commands;
using PatientMicroservice.Interfaces;
using PatientMicroservice.Queries;


namespace Mono.DependencyInjection
{
	public static class ServiceRegistrationExtensions
	{

		public static IServiceCollection AddAppointmentService(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(AppointmentMicroservice.Entities.MappingProfile));
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AppointmentRepository).Assembly));
			services.AddScoped<IAppointmentRepository, AppointmentRepository>();
            services.AddScoped<IPatientServiceClient, PatientServiceClient>();
			services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
			services.AddScoped<AppointmentMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddControllers().AddApplicationPart(typeof(AppointmentMicroservice.Controllers.AppointmentController).Assembly);
			services.AddFluentValidationAutoValidation();
            services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(UpsertAppointmentCommandValidator).Assembly);
            services.AddValidatorsFromAssembly(typeof(DeleteAppointmentCommandValidator).Assembly);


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
			services.AddFluentValidationAutoValidation();
            services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(AddUserCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(ValidateUserValidator).Assembly);
			
			return services;
		}

		public static IServiceCollection AddDoctorService(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(DoctorMicroservice.Entities.MappingProfile));
			services.AddHttpClient();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DoctorRepository).Assembly));
			services.AddScoped<IDoctorRepository, DoctorRepository>();
			services.AddScoped<DoctorMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddControllers().AddApplicationPart(typeof(DoctorMicroservice.Controllers.DoctorController).Assembly);
			services.AddFluentValidationAutoValidation();
            services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(UpsertDoctorCommandValidator).Assembly);
            services.AddValidatorsFromAssembly(typeof(DeleteDoctorCommandValidator).Assembly);
            services.AddValidatorsFromAssembly(typeof(AddScheduleCommandValidator).Assembly);

			return services;
		}

		public static IServiceCollection AddPatientService(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(PatientMicroservice.Entities.MappingProfile));
			services.AddHttpClient();
			services.AddScoped<ICacheService, CacheService>();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PatientRepository).Assembly));
			services.AddScoped<IPatientRepository, PatientRepository>();
			services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
			services.AddScoped<PatientMicroservice.Entities.CosmosDbContext>();
			services.AddSingleton<IHostedService, DbInitializerService>();
			services.AddControllers().AddApplicationPart(typeof(PatientMicroservice.Controllers.PatientController).Assembly);
			services.AddFluentValidationAutoValidation();
            services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(UpsertPatientCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(AddMedicalRecordCommandValidator).Assembly);
            services.AddValidatorsFromAssembly(typeof(AddPrescriptionCommandValidator).Assembly);
            services.AddValidatorsFromAssembly(typeof(DeletePatientCommandValidator).Assembly);
			services.AddTransient<GetAllPatientsQueryHandler>();

			return services;
		}
			public  static IServiceCollection AddApiService(this IServiceCollection services, ApiServiceSettings settings)
           {
            foreach (var key in settings.Apis.Keys)
            {
                services.AddHttpClient(key, client => client.BaseAddress = settings.GetBaseUri(key));
            }
            return services.AddTransient<IApiService, ApiService>();
        }
    
	}
}

