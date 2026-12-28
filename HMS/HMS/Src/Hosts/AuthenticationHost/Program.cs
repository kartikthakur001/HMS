using AuthenticationMicroservice.Controllers;
using AuthenticationMicroservice.Repository;
using Hms.Hosting;
using System.Diagnostics.CodeAnalysis;

// The Authentication service on its own. Sign-in checks and the request pipeline are the same as in Mono (see Hms.Hosting).
var builder = WebApplication.CreateBuilder(args);

builder.AddHmsPlatform("HMS Authentication API");
builder.Services.AddAuthService();
builder.Services.AddAccountLifecycle();
// Per-IP limit on the anonymous sign-up endpoints (see SignUpRateLimit).
builder.Services.AddSignUpRateLimiting();
builder.Services.ServeOnlyControllersOf<AuthController>();

var app = builder.Build();
app.UseHmsPipeline(rateLimited: true);

await app.RunAsync();

namespace Hms.AuthenticationHost
{
	/// <summary>Lets tests start this host.</summary>
	[SuppressMessage("Major Code Smell", "S2094:Classes should not be empty",
		Justification = "WebApplicationFactory needs a public type from this assembly; Program would clash across hosts.")]
	public sealed class AuthenticationHostMarker;
}
