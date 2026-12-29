using AuthenticationMicroservice.Repository;
using Common.Notifications;
using DoctorClient;
using Hms.Hosting;
using Hms.Hosting.Health;
using PatientClient;
using System.Diagnostics.CodeAnalysis;

// The combined host: all four services in one process. This is what the demo deploys.
var builder = WebApplication.CreateBuilder(args);

builder.AddHmsPlatform("Hospital Management System");

// Events between services (RabbitMQ when EventBus:RabbitMQ:ConnectionString is set, otherwise in-process) and SignalR.
var eventBusTransport = builder.Services.AddHmsEventing(builder.Configuration);

builder.Services.AddAuthService();
builder.Services.AddPatientService();
builder.Services.AddAppointmentService();
builder.Services.AddDoctorService();
// After the services above, so its startup work runs after DbStarterService has created the containers.
builder.Services.AddAccountLifecycle();
// Per-IP limit on the anonymous sign-up endpoints (see SignUpRateLimit).
builder.Services.AddSignUpRateLimiting();
builder.Services.AddCareRelationships();
builder.Services.AddDisabledRecordLookup();
builder.Services.AddScoped<IPatientServiceClient, PatientServiceClient>();
builder.Services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
builder.AddHmsServiceClients();
builder.Services.AddCachedRecordsCheck();

var app = builder.Build();
app.Logger.LogInformation("Event bus transport: {Transport}.", eventBusTransport);

app.UseHmsPipeline(rateLimited: true);
app.MapHub<NotificationsHub>(NotificationsHub.Path);

await app.RunAsync();

namespace Hms.MonoHost
{
	/// <summary>Lets tests start this host.</summary>
	[SuppressMessage("Major Code Smell", "S2094:Classes should not be empty",
		Justification = "WebApplicationFactory needs a public type from this assembly; Program would clash across hosts.")]
	public sealed class MonoHostMarker;
}
