using AuthenticationMicroservice.Repository;
using Common.Auditing;
using Common.Authorization;
using Common.Caching;
using Common.ClientService;
using Common.Hosting;
using Common.Notifications;
using Common.Security;
using Hms.Hosting.Health;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace Hms.Hosting
{
	/// <summary>
	/// What every API host needs, whichever services it runs: sign-in checks, authorization, Swagger, Redis,
	/// Cosmos DB, CORS, error answers and health checks. One copy, so a standalone service can't be weaker than the combined host.
	/// </summary>
	public static class PlatformRegistration
	{
		public static WebApplicationBuilder AddHmsPlatform(this WebApplicationBuilder builder, string apiTitle)
		{
			var services = builder.Services;
			var configuration = builder.Configuration;

			services.AddHmsSwagger(apiTitle);
			services.AddHmsAuthentication(configuration);

			services.AddStackExchangeRedisCache(options =>
			{
				options.Configuration = configuration["RedisCacheOptions:Configuration"]; // Connection string for Redis
				options.InstanceName = configuration["RedisCacheOptions:InstanceName"]; // Optional instance name
			});

			// Cosmos DB connection from configuration (emulator defaults in appsettings.json; cloud values from app settings).
			services.AddCosmosContexts(CosmosDbSettings.FromConfiguration(configuration));
			// Only when Cors:AllowedOrigins is set, for a frontend hosted on another origin.
			services.AddFrontendCors(configuration);

			// Every token is checked against the account's current status, so every host needs these.
			services.TryAddSingleton(TimeProvider.System);
			services.TryAddSingleton<AccountStatusCache>();
			services.TryAddScoped<AccountStatusService>();
			// AdminAuditMiddleware stores admin writes through it.
			services.TryAddSingleton<IAuditLog, AuditLog>();

			services.AddScoped<ICacheService, CacheService>();
			services.AddHttpContextAccessor();

			// UseExceptionHandler needs a fallback for when no handler answers; AddProblemDetails is that fallback.
			services.AddProblemDetails();
			services.AddExceptionHandler<GlobalExceptionHandler>();
			services.AddHmsHealthChecks();
			return builder;
		}

		/// <summary>Named HTTP clients for calls to other services, from "ClientServiceSettings".</summary>
		public static WebApplicationBuilder AddHmsServiceClients(this WebApplicationBuilder builder)
		{
			var settings = builder.Configuration.GetSection("ClientServiceSettings").Get<ClientServiceSettings>()
				?? throw new InvalidOperationException("ClientServiceSettings section is missing or invalid.");
			builder.Services.AddClientService(settings);
			return builder;
		}

		private static void AddHmsSwagger(this IServiceCollection services, string apiTitle)
		{
			services.AddEndpointsApiExplorer();
			services.AddSwaggerGen(c =>
			{
				c.SwaggerDoc("v1", new OpenApiInfo { Title = apiTitle, Version = "v1" });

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
				c.AddSecurityRequirement(
					new OpenApiSecurityRequirement
					{
						{
							new OpenApiSecurityScheme
							{
								Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
							},
							Array.Empty<string>() // No scopes required
						},
					}
				);
			});
		}

		private static void AddHmsAuthentication(this IServiceCollection services, IConfiguration configuration)
		{
			// Loaded now, so a host with no usable key fails at startup and not on the first request.
			var signingKey = JwtSigningKey.Load(configuration);

			services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
						ValidAudience = configuration["Jwt:Audience"],
						ValidIssuer = configuration["Jwt:Issuer"],
						IssuerSigningKey = signingKey,
						RoleClaimType = AppClaims.Role,
						NameClaimType = AppClaims.UserName,
					};
				});

			services.AddAuthorization(options =>
			{
				options.DefaultPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
					.RequireAuthenticatedUser()
					.Build();

				// Any endpoint without its own [Authorize] or [AllowAnonymous] still requires a signed-in user.
				options.FallbackPolicy = options.DefaultPolicy;

				AppPolicies.Configure(options);
			});
		}
	}
}
