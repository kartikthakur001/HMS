using AppointmentMicroservice.Repository;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Common.EventBus;
using Common.EventBus.RabbitMQ;
using Common.Notifications;
using DoctorMicroservice.Repository;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PatientMicroservice.Repository;

namespace Hms.Hosting
{
	/// <summary>
	/// What a host that runs one service needs from the others. The services share one database, so these read or
	/// write another service's containers directly, exactly as the combined host does.
	/// </summary>
	public static class StandaloneRegistration
	{
		/// <summary>Record stores used when an account is signed up, disabled or purged (Authentication).</summary>
		public static IServiceCollection AddAccountLifecycle(this IServiceCollection services)
		{
			services.TryAddScoped<IPatientRepository, PatientRepository>();
			services.TryAddScoped<IDoctorRepository, DoctorRepository>();
			services.TryAddScoped<IAppointmentRepository, AppointmentRepository>();
			// Registered after AddAuthService so it runs after DbStarterService has created the containers.
			services.AddHostedService<AdminSeedService>();
			services.AddScoped<ILinkedRecordAnonymizer, LinkedRecordAnonymizer>();
			services.AddScoped<IPatientRecordWriter, PatientRecordWriter>();
			services.AddScoped<AccountPurger>();
			services.AddHostedService<AccountPurgeService>();
			return services;
		}

		/// <summary>Which patients a doctor has, read from appointments (Patient).</summary>
		public static IServiceCollection AddCareRelationships(this IServiceCollection services)
		{
			services.TryAddScoped<IAppointmentRepository, AppointmentRepository>();
			services.AddScoped<ICareRelationships, CareRelationships>();
			return services;
		}

		/// <summary>Which doctor records belong to disabled logins (Doctor, Appointment).</summary>
		public static IServiceCollection AddDisabledRecordLookup(this IServiceCollection services)
		{
			services.TryAddSingleton<UserPasswordService>();
			services.TryAddScoped<IAuth, AuthService>();
			services.AddScoped<IDisabledRecordLookup, DisabledRecordLookup>();
			return services;
		}

		/// <summary>
		/// The event bus for a host that runs one service. The in-process bus can't reach the other hosts, so outside
		/// Development a broker is required: otherwise events would be marked as sent and silently lost.
		/// </summary>
		public static WebApplicationBuilder AddStandaloneEventBus(this WebApplicationBuilder builder)
		{
			builder.Services.TryAddSingleton(TimeProvider.System);
			var transport = builder.Services.AddEventBus(builder.Configuration);
			if (transport == EventBusTransport.InMemory && !builder.Environment.IsDevelopment())
			{
				throw new InvalidOperationException(
					$"{RabbitMqOptions.SectionName}:ConnectionString is required when a service runs on its own.");
			}
			return builder;
		}

		/// <summary>Live notices to the browser, for the hosts whose event handlers send them (Patient, Doctor).</summary>
		public static IServiceCollection AddHmsNotifications(this IServiceCollection services)
		{
			services.AddSignalR();
			services.AddSingleton<INotificationSender, SignalRNotificationSender>();
			return services;
		}

		/// <summary>
		/// Serves only the controllers in <typeparamref name="TController"/>'s assembly. ASP.NET Core otherwise maps the
		/// controllers of every referenced service, which would expose their endpoints from this host.
		/// Call it after all other service registrations.
		/// </summary>
		public static IServiceCollection ServeOnlyControllersOf<TController>(this IServiceCollection services)
			where TController : ControllerBase
		{
			services.AddControllers().ConfigureApplicationPartManager(manager =>
			{
				manager.ApplicationParts.Clear();
				manager.ApplicationParts.Add(new AssemblyPart(typeof(TController).Assembly));
			});
			return services;
		}
	}
}
