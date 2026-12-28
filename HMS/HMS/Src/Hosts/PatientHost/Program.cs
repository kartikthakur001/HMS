using Common.EventBus;
using Common.IntegrationEvents;
using Common.Notifications;
using DoctorClient;
using Hms.Hosting;
using PatientMicroservice.Controllers;
using PatientMicroservice.IntegrationEvents;
using System.Diagnostics.CodeAnalysis;

// The Patient service on its own. Sign-in checks and the request pipeline are the same as in Mono (see Hms.Hosting).
var builder = WebApplication.CreateBuilder(args);

builder.AddHmsPlatform("HMS Patient API");
builder.AddStandaloneEventBus();
builder.Services.AddIntegrationEventHandler<AppointmentCancelledIntegrationEvent, AppointmentCancelledByDoctorHandler>();
builder.Services.AddHmsNotifications();
builder.Services.AddPatientService();
builder.Services.AddCareRelationships();
builder.Services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
builder.AddHmsServiceClients();
builder.Services.ServeOnlyControllersOf<PatientController>();

var app = builder.Build();
app.UseHmsPipeline();
app.MapHub<NotificationsHub>(NotificationsHub.Path);

await app.RunAsync();

namespace Hms.PatientHost
{
	/// <summary>Lets tests start this host.</summary>
	[SuppressMessage("Major Code Smell", "S2094:Classes should not be empty",
		Justification = "WebApplicationFactory needs a public type from this assembly; Program would clash across hosts.")]
	public sealed class PatientHostMarker;
}
