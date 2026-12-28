using System.Net;
using System.Text.Json;
using Hms.AppointmentHost;
using Hms.AuthenticationHost;
using Hms.DoctorHost;
using Hms.PatientHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HostingTests
{
	/// <summary>
	/// Each standalone host starts by itself, serves only its own controller and refuses anonymous calls.
	/// Background services are removed, so no Cosmos DB, Redis or broker is needed.
	/// Development also makes the container check, at startup, that every registration can be built.
	/// </summary>
	public class StandaloneHostTests
	{
		[Fact]
		public Task Authentication_ServesOnlyItsOwnEndpoints() =>
			AssertStandsAlone<AuthenticationHostMarker>("Auth", "/Auth/UsersAsync");

		[Fact]
		public Task Patient_ServesOnlyItsOwnEndpoints() =>
			AssertStandsAlone<PatientHostMarker>("Patient", "/Patients/GetAllPatientsDataAsync");

		[Fact]
		public Task Doctor_ServesOnlyItsOwnEndpoints() =>
			AssertStandsAlone<DoctorHostMarker>("Doctor", "/Doctors/GetAllDoctorsAsync");

		[Fact]
		public Task Appointment_ServesOnlyItsOwnEndpoints() =>
			AssertStandsAlone<AppointmentHostMarker>("Appointment", "/Appointments/GetAllAppointmentsAsync");

		[Fact]
		public void Patient_InProductionWithoutABroker_RefusesToStart() => AssertNeedsBroker<PatientHostMarker>();

		[Fact]
		public void Doctor_InProductionWithoutABroker_RefusesToStart() => AssertNeedsBroker<DoctorHostMarker>();

		[Fact]
		public void Appointment_InProductionWithoutABroker_RefusesToStart() => AssertNeedsBroker<AppointmentHostMarker>();

		// A token is only good across services if they all agree on who issues it and for whom.
		[Theory]
		[InlineData("AuthenticationHost")]
		[InlineData("PatientHost")]
		[InlineData("DoctorHost")]
		[InlineData("AppointmentHost")]
		public void TokenSettings_MatchTheCombinedHost(string host)
		{
			var expected = Jwt("Services", "Mono");
			var actual = Jwt("Hosts", host);

			Assert.Equal(expected.GetProperty("Issuer").GetString(), actual.GetProperty("Issuer").GetString());
			Assert.Equal(expected.GetProperty("Audience").GetString(), actual.GetProperty("Audience").GetString());
			Assert.False(actual.TryGetProperty("Key", out _), "The signing key is a secret and must not be checked in.");
		}

		private static async Task AssertStandsAlone<TMarker>(string controller, string protectedPath) where TMarker : class
		{
			using var factory = Start<TMarker>(Environments.Development);
			using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

			var response = await client.GetAsync(protectedPath);
			var controllers = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
				.Select(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerName)
				.OfType<string>()
				.Distinct()
				.ToList();

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
			Assert.Equal(new[] { controller }, controllers);
		}

		private static void AssertNeedsBroker<TMarker>() where TMarker : class
		{
			using var factory = Start<TMarker>(Environments.Production);

			var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

			Assert.Contains("EventBus:RabbitMQ:ConnectionString", error.Message);
		}

		private static WebApplicationFactory<TMarker> Start<TMarker>(string environment) where TMarker : class =>
			new WebApplicationFactory<TMarker>().WithWebHostBuilder(builder =>
			{
				builder.UseEnvironment(environment);
				// A throwaway key, new on every run. No host has a signing key in a settings file.
				builder.UseSetting("Jwt:Key", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)));
				builder.ConfigureTestServices(services =>
				{
					var background = services
						.Where(d => d.ServiceType == typeof(IHostedService)
							&& d.ImplementationType?.Namespace?.StartsWith("Microsoft.", StringComparison.Ordinal) != true)
						.ToList();
					foreach (var descriptor in background)
					{
						services.Remove(descriptor);
					}
				});
			});

		private static JsonElement Jwt(string folder, string project)
		{
			for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
			{
				var path = Path.Combine(directory.FullName, "Src", folder, project, "appsettings.json");
				if (File.Exists(path))
				{
					using var document = JsonDocument.Parse(File.ReadAllText(path));
					return document.RootElement.GetProperty("Jwt").Clone();
				}
			}
			throw new FileNotFoundException($"appsettings.json for {project} not found above the test output folder.");
		}
	}
}
