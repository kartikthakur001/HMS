using AuthenticationMicroservice.Controllers;
using AuthenticationMicroservice.Repository;
using Hms.Hosting;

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
	public sealed class AuthenticationHostMarker;
}
