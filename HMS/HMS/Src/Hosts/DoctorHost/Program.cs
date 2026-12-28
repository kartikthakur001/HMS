using Common.EventBus;
using Common.IntegrationEvents;
using Common.Notifications;
using DoctorMicroservice.Controllers;
using DoctorMicroservice.IntegrationEvents;
using Hms.Hosting;
using System.Diagnostics.CodeAnalysis;

// The Doctor service on its own. Sign-in checks and the request pipeline are the same as in Mono (see Hms.Hosting).
var builder = WebApplication.CreateBuilder(args);

builder.AddHmsPlatform("HMS Doctor API");
builder.AddStandaloneEventBus();
builder.Services.AddIntegrationEventHandler<AppointmentCancelledIntegrationEvent, AppointmentCancelledByPatientHandler>();
builder.Services.AddHmsNotifications();
builder.Services.AddDoctorService();
builder.Services.AddDisabledRecordLookup();
builder.Services.ServeOnlyControllersOf<DoctorController>();

var app = builder.Build();
app.UseHmsPipeline();
app.MapHub<NotificationsHub>(NotificationsHub.Path);

await app.RunAsync();

namespace Hms.DoctorHost
{
	/// <summary>Lets tests start this host.</summary>
	[SuppressMessage("Major Code Smell", "S2094:Classes should not be empty",
		Justification = "WebApplicationFactory needs a public type from this assembly; Program would clash across hosts.")]
	public sealed class DoctorHostMarker;
}
