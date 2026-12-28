using System.Text;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Common.Caching;
using Common.ClientService;
using Common.Hosting;
using Common.Notifications;
using DoctorClient;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Mono.DependencyInjection;
using PatientClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Define the Swagger document
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Hospital Management System", Version = "v1" });

    // Configure JWT Bearer authentication
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description =
            "JWT Authorization header using the Bearer schema. \r\n\r\n"
            + "Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\n"
            + "Example: \"Bearer 1Pasteyourtoken\"",
    };

    c.AddSecurityDefinition("Bearer", securityScheme);

    // Add security requirement for the defined schema
    c.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>() // No scopes required
            },
        }
    );
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        // Keep claim names exactly as issued ("role", "Id", "PatientId", ...) instead of mapping them to long URIs.
        options.MapInboundClaims = false;
        options.Events = new JwtBearerEvents
        {
            // Browsers can't set headers on a WebSocket, so the SignalR client sends the token as ?access_token=.
            // Accepted on the hub path only, so tokens don't end up in query strings (and logs) anywhere else.
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(NotificationsHub.Path))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            // Refuse a valid-looking token whose account was disabled, deleted or re-roled after it was issued.
            OnTokenValidated = async context =>
            {
                var status = context.HttpContext.RequestServices.GetRequiredService<AccountStatusService>();
                var refusal = await status.GetRefusalReasonAsync(context.Principal!);
                if (refusal is not null)
                {
                    context.Fail(refusal);
                }
            },
        };
        options.TokenValidationParameters = new TokenValidationParameters()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing or invalid"))),
            RoleClaimType = AppClaims.Role,
            NameClaimType = AppClaims.UserName,
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();

    // Any endpoint without its own [Authorize] or [AllowAnonymous] still requires a signed-in user.
    options.FallbackPolicy = options.DefaultPolicy;

    AppPolicies.Configure(options);
});

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["RedisCacheOptions:Configuration"]; // Connection string for Redis
    options.InstanceName = builder.Configuration["RedisCacheOptions:InstanceName"]; // Optional instance name
});

// Cosmos DB connection from configuration (emulator defaults in appsettings.json; cloud values from app settings).
builder.Services.AddCosmosContexts(CosmosDbSettings.FromConfiguration(builder.Configuration));
// Only when Cors:AllowedOrigins is set, for a frontend hosted on another origin.
var corsEnabled = builder.Services.AddFrontendCors(builder.Configuration);

// Events between services (RabbitMQ when EventBus:RabbitMQ:ConnectionString is set, otherwise in-process) and SignalR.
var eventBusTransport = builder.Services.AddHmsEventing(builder.Configuration);

builder.Services.AddAuthService();
builder.Services.AddPatientService();
builder.Services.AddAppointmentService();
builder.Services.AddDoctorService();
// Registered after the services above so it runs after DbStarterService has created the containers.
builder.Services.AddHostedService<AdminSeedService>();
builder.Services.AddScoped<ILinkedRecordAnonymizer, LinkedRecordAnonymizer>();
builder.Services.AddScoped<IPatientRecordWriter, PatientRecordWriter>();
// Per-IP limit on the anonymous sign-up endpoints (see SignUpRateLimit).
builder.Services.AddSignUpRateLimiting();
builder.Services.AddScoped<ICareRelationships, CareRelationships>();
builder.Services.AddScoped<IDisabledRecordLookup, DisabledRecordLookup>();
builder.Services.AddScoped<AccountPurger>();
builder.Services.AddHostedService<AccountPurgeService>();
builder.Services.AddScoped<IPatientServiceClient, PatientServiceClient>();
builder.Services.AddScoped<IDoctorServiceClient, DoctorServiceClient>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddHttpContextAccessor();
var apiServiceSettings = builder
    .Configuration.GetSection("ClientServiceSettings")
    .Get<ClientServiceSettings>();

if (apiServiceSettings != null)
{
    builder.Services.AddClientService(apiServiceSettings);
}
else
{
    throw new InvalidOperationException("ClientServiceSettings section is missing or invalid.");
}

var app = builder.Build();
app.Logger.LogInformation("Event bus transport: {Transport}.", eventBusTransport);

// Configure the HTTP request pipeline.
// First, so the rate limits and logs below see the caller's address and not App Service's proxy.
app.UseAppServiceClientIp(app.Configuration);
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseHttpsRedirection();
if (corsEnabled)
{
    // Before authentication, so preflight OPTIONS requests are answered without a token.
    app.UseCors();
}
app.UseAuthentication();
// After authentication, so the admin can be told apart from anonymous callers and isn't limited.
app.UseRateLimiter();
app.UseMiddleware<AdminAuditMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>(NotificationsHub.Path);

await app.RunAsync();
