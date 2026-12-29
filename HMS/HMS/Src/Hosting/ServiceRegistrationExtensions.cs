using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Repository;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Invites;
using AuthenticationMicroservice.Passwords;
using AuthenticationMicroservice.Repository;
using Common.Caching;
using DoctorClient;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Repository;
using FluentValidation;
using FluentValidation.AspNetCore;
using PatientClient;
using PatientMicroservice.Commands;
using PatientMicroservice.Repository;
using Common.ClientService;
using Common.Hosting;

namespace Hms.Hosting
{
	public static class ServiceRegistrationExtensions
	{

		public static IServiceCollection AddAppointmentService(this IServiceCollection services)
		{
			// License key comes from the AUTOMAPPER_LICENSE_KEY environment variable when set.
			services.AddAutoMapper(_ => { }, typeof(AppointmentMicroservice.Entities.MappingProfile));
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AppointmentRepository).Assembly));
			services.AddScoped<IAppointmentRepository, AppointmentRepository>();
			services.AddScoped<IPatientServiceClient, PatientServiceClient>();
			services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
			services.AddScoped<IClientService, ClientService>();
			services.AddSingleton<IHostedService, DbStarterService>();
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
			services.AddSingleton<Common.Auditing.IAuditLog, AuditLog>();
			services.AddSingleton<UserPasswordService>();
			services.AddSingleton<LoginThrottle>();
			// Backed by the shared IDistributedCache (Redis, registered in Program.cs) so every instance sees an
			// account change on its next request. See AccountStatusCache for the failure contract.
			services.AddSingleton(TimeProvider.System);
			services.AddSingleton<AccountStatusCache>();
			services.AddScoped<AccountStatusService>();
			// Doctor invite emails. Missing Gmail settings don't stop the app; the admin is told nothing was sent.
			services.AddOptions<GmailOptions>().BindConfiguration(GmailOptions.SectionName);
			services.AddOptions<InviteOptions>().BindConfiguration(InviteOptions.SectionName);
			services.AddSingleton<IEmailSender, GmailEmailSender>();
			services.AddScoped<DoctorInvites>();
			// Password reset uses the same sender and frontend address as the invites.
			services.AddSingleton<PasswordThrottle>();
			services.AddSingleton<PasswordResetQueue>();
			services.AddScoped<PasswordResets>();
			services.AddHostedService<PasswordResetWorker>();
			services.AddSingleton<IHostedService, DbStarterService>();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AuthService).Assembly));
			services.AddControllers().AddApplicationPart(typeof(AuthenticationMicroservice.Controllers.AuthController).Assembly);
			services.AddFluentValidationAutoValidation();
			services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(RegistorUserCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(ValidateUserValidator).Assembly);

			return services;
		}

		public static IServiceCollection AddDoctorService(this IServiceCollection services)
		{
			// License key comes from the AUTOMAPPER_LICENSE_KEY environment variable when set.
			services.AddAutoMapper(_ => { }, typeof(DoctorMicroservice.Entities.MappingProfile));
			services.AddHttpClient();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DoctorRepository).Assembly));
			services.AddScoped<IDoctorRepository, DoctorRepository>();
			services.AddScoped<Common.Scheduling.ISlotReservations, DoctorMicroservice.Repository.SlotReservations>();
			services.AddSingleton<IHostedService, DbStarterService>();
			services.AddControllers().AddApplicationPart(typeof(DoctorMicroservice.Controllers.DoctorController).Assembly);
			services.AddFluentValidationAutoValidation();
			services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(UpsertDoctorCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(DeleteDoctorCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(UpsertScheduleCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(DeleteScheduleCommandValidator).Assembly);

			return services;
		}

		public static IServiceCollection AddPatientService(this IServiceCollection services)
		{
			// License key comes from the AUTOMAPPER_LICENSE_KEY environment variable when set.
			services.AddAutoMapper(_ => { }, typeof(PatientMicroservice.Entities.MappingProfile));
			services.AddHttpClient();
			services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PatientRepository).Assembly));
			services.AddScoped<IPatientRepository, PatientRepository>();
			services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
            services.AddScoped<IClientService, ClientService>();
			services.AddSingleton<IHostedService, DbStarterService>();
			services.AddControllers().AddApplicationPart(typeof(PatientMicroservice.Controllers.PatientController).Assembly);
			services.AddFluentValidationAutoValidation();
			services.AddFluentValidationClientsideAdapters();
			services.AddValidatorsFromAssembly(typeof(UpsertPatientCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(AddMedicalRecordCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(AddPrescriptionCommandValidator).Assembly);
			services.AddValidatorsFromAssembly(typeof(DeletePatientCommandValidator).Assembly);
	
			return services;
		}
		// One registration per service's context, all pointed at the database in CosmosdbSettings.
		// Registered here rather than in each Add*Service so the connection comes from configuration, not code.
		public static IServiceCollection AddCosmosContexts(this IServiceCollection services, CosmosDbSettings settings)
		{
			// DbStarterService reads it to choose between creating containers (key) and checking they exist (Entra ID).
			services.AddSingleton(settings);
			services.AddDbContext<AppointmentMicroservice.Entities.CosmosDbContext>(settings.Apply);
			services.AddDbContext<AuthenticationMicroservice.Entities.CosmosDbContext>(settings.Apply);
			services.AddDbContext<DoctorMicroservice.Entities.CosmosDbContext>(settings.Apply);
			services.AddDbContext<PatientMicroservice.Entities.CosmosDbContext>(settings.Apply);
			return services;
		}

		public static IServiceCollection AddClientService(this IServiceCollection services, ClientServiceSettings settings)
		{
			foreach (var key in settings.Apis.Keys)
			{
				services.AddHttpClient(key, client => client.BaseAddress = settings.GetBaseUri(key));
			}
			return services.AddScoped<IClientService, ClientService>();
		}
	}
}

