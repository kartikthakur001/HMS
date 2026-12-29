using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Common.Enums;
using DoctorMicroservice.Entities;
using Hms.MonoHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Patient = PatientMicroservice.Entities.Patient;
using AuthDb = AuthenticationMicroservice.Entities.CosmosDbContext;
using AppointmentDb = AppointmentMicroservice.Entities.CosmosDbContext;
using DoctorDb = DoctorMicroservice.Entities.CosmosDbContext;
using PatientDb = PatientMicroservice.Entities.CosmosDbContext;

namespace HostingTests
{
	/// <summary>
	/// The host the demo deploys, with real HTTP, sign-in, controllers, repositories and cache serialization.
	/// Only the stores are swapped: Cosmos DB for EF's in-memory store and Redis for an in-memory cache.
	/// </summary>
	public sealed class MonoApp : WebApplicationFactory<MonoHostMarker>
	{
		public const string FrontendOrigin = "https://hms-demo.pages.dev";
		private const string Password = "correct-horse-battery";

		private readonly string _database = "mono-" + Guid.NewGuid();
		private readonly Action<IServiceCollection>? _change;

		public MonoApp(Action<IServiceCollection>? change = null)
		{
			_change = change;
		}

		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment(Environments.Production);
			builder.UseSetting("Cors:AllowedOrigins:0", FrontendOrigin);
			builder.ConfigureTestServices(services =>
			{
				// They would create containers, seed the admin and poll the outbox; none of that is under test.
				services.RemoveAll<IHostedService>();
				UseInMemory<AuthDb>(services);
				UseInMemory<AppointmentDb>(services);
				UseInMemory<DoctorDb>(services);
				UseInMemory<PatientDb>(services);
				services.RemoveAll<IDistributedCache>();
				services.AddDistributedMemoryCache();
				// Booking calls the Doctors and Patients endpoints over HTTP; send those calls back to this host.
				services.ConfigureAll<HttpClientFactoryOptions>(options =>
					options.HttpMessageHandlerBuilderActions.Add(handler => handler.PrimaryHandler = Server.CreateHandler()));
				_change?.Invoke(services);
			});
		}

		public HttpClient NewClient(string? token = null)
		{
			var client = CreateClient(new WebApplicationFactoryClientOptions
			{
				// Https, or every call is redirected. A redirect would hide the answer under test.
				BaseAddress = new Uri("https://localhost"),
				AllowAutoRedirect = false,
			});
			client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
			return client;
		}

		public async Task<HttpClient> SignInAdminAsync()
		{
			var admin = new User("Admin", "admin@example.com", AppRoles.Admin);
			await SaveLoginAsync(admin);
			return await SignInAsync(admin.Email);
		}

		/// <summary>A doctor open for the whole of <paramref name="day"/>, with a login.</summary>
		public async Task<(HttpClient Client, Guid DoctorId)> SignInDoctorAsync(DateOnly day)
		{
			var doctor = new Doctor("Mehta", Specialization.Cardiology, "L-1", "9999999999", "City Care") { DoctorID = Guid.NewGuid() };
			doctor.Schedules.Add(new Schedule(day, new TimeOnly(10, 0), new TimeOnly(12, 0), true) { ScheduleID = Guid.NewGuid() });
			await WithAsync<DoctorDb>(database =>
			{
				database.Entry(doctor).Property("CreatedAt").CurrentValue = DateTime.UtcNow;
				database.Add(doctor);
			});

			var login = new User("Mehta", "mehta@example.com", AppRoles.Doctor);
			login.AssignRole(AppRoles.Doctor, patientId: null, doctor.DoctorID);
			await SaveLoginAsync(login);
			return (await SignInAsync(login.Email), doctor.DoctorID);
		}

		/// <summary>Signs up through the public endpoint, as the login page does.</summary>
		public async Task<(HttpClient Client, Guid PatientId)> SignUpPatientAsync()
		{
			using var anonymous = NewClient();
			var response = await anonymous.PostAsJsonAsync("/Auth/SignUpPatientAsync", new
			{
				name = "Asha Verma",
				email = "asha@example.com",
				password = Password,
				dateOfBirth = "1990-04-12",
				gender = "female",
				contactNumber = "5550100123",
			});
			response.EnsureSuccessStatusCode();
			var client = NewClient(await response.Content.ReadAsStringAsync());

			using var scope = Services.CreateScope();
			var patient = await scope.ServiceProvider.GetRequiredService<PatientDb>().Patients.SingleAsync();
			return (client, patient.PatientId);
		}

		private async Task<HttpClient> SignInAsync(string email)
		{
			using var anonymous = NewClient();
			var response = await anonymous.PostAsJsonAsync("/Auth/ValidateUserAsync", new { email, password = Password });
			response.EnsureSuccessStatusCode();
			return NewClient(await response.Content.ReadAsStringAsync());
		}

		private Task SaveLoginAsync(User user)
		{
			Services.GetRequiredService<UserPasswordService>().SetPassword(user, Password);
			return WithAsync<AuthDb>(database =>
			{
				database.Entry(user).Property("CreatedAt").CurrentValue = DateTime.UtcNow;
				database.Add(user);
			});
		}

		private async Task WithAsync<TContext>(Action<TContext> change) where TContext : DbContext
		{
			using var scope = Services.CreateScope();
			var database = scope.ServiceProvider.GetRequiredService<TContext>();
			change(database);
			await database.SaveChangesAsync();
		}

		private void UseInMemory<TContext>(IServiceCollection services) where TContext : DbContext
		{
			services.RemoveAll<DbContextOptions<TContext>>();
			services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
			services.AddDbContext<TContext>(options => options
				.UseInMemoryDatabase($"{_database}-{typeof(TContext).FullName}")
				.ReplaceService<IModelCustomizer, EmbeddedMedicalRecord>());
		}

		/// <summary>Cosmos DB embeds a patient's medical record by convention; the in-memory store has to be told.</summary>
		private sealed class EmbeddedMedicalRecord(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
		{
			public override void Customize(ModelBuilder modelBuilder, DbContext context)
			{
				base.Customize(modelBuilder, context);
				if (context is PatientDb)
				{
					modelBuilder.Entity<Patient>().OwnsOne(patient => patient.MedicalRecord);
				}
			}
		}
	}
}
