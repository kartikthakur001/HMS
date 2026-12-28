using AppointmentMicroservice.Controllers;
using AppointmentMicroservice.Outbox;
using Common.EventBus;
using Common.Scheduling;
using DoctorClient;
using Hms.Hosting;
using PatientClient;
using System.Diagnostics.CodeAnalysis;

// The Appointment service on its own. Sign-in checks and the request pipeline are the same as in Mono (see Hms.Hosting).
var builder = WebApplication.CreateBuilder(args);

builder.AddHmsPlatform("HMS Appointment API");
builder.AddStandaloneEventBus();
builder.Services.AddOutboxDispatcher<AppointmentOutboxDispatcher>();
builder.Services.AddAppointmentService();
builder.Services.AddDisabledRecordLookup();
// Booking holds the slot on the doctor record, in the same database.
builder.Services.AddScoped<ISlotReservations, DoctorMicroservice.Repository.SlotReservations>();
builder.Services.AddScoped<IPatientServiceClient, PatientServiceClient>();
builder.Services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
builder.AddHmsServiceClients();
builder.Services.ServeOnlyControllersOf<AppointmentController>();

var app = builder.Build();
app.UseHmsPipeline();

await app.RunAsync();

namespace Hms.AppointmentHost
{
	/// <summary>Lets tests start this host.</summary>
	[SuppressMessage("Major Code Smell", "S2094:Classes should not be empty",
		Justification = "WebApplicationFactory needs a public type from this assembly; Program would clash across hosts.")]
	public sealed class AppointmentHostMarker;
}
