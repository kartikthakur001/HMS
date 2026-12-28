using Common.EventBus;
using Common.IntegrationEvents;
using Common.Notifications;
using DoctorClient;
using Hms.Hosting;
using PatientMicroservice.Controllers;
using PatientMicroservice.IntegrationEvents;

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
	public sealed class PatientHostMarker;
}
