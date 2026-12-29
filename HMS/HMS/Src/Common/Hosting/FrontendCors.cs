using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Hosting
{
	/// <summary>
	/// CORS for a frontend served from another origin (for example Cloudflare Pages calling App Service).
	/// Origins come from "Cors:AllowedOrigins", either as an array (Cors__AllowedOrigins__0, __1, ...) or as one
	/// comma-separated value. With no origins configured, no CORS policy is registered and cross-origin calls stay blocked.
	/// Tokens travel in the Authorization header, not cookies, so credentials are deliberately not allowed.
	/// </summary>
	public static class FrontendCors
	{
		public const string SectionName = "Cors:AllowedOrigins";

		public static string[] ReadAllowedOrigins(IConfiguration configuration)
		{
			var section = configuration.GetSection(SectionName);
			var values = section.GetChildren().Any()
				? section.GetChildren().Select(child => child.Value ?? "")
				: (section.Value ?? "").Split(',');

			// Browsers send the Origin header without a trailing slash, so "https://x.pages.dev/" would never match.
			return values
				.Select(origin => origin.Trim().TrimEnd('/'))
				.Where(origin => origin.Length > 0)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}

		/// <summary>Registers the default CORS policy. Returns false, registering nothing, when no origin is configured.</summary>
		public static bool AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
		{
			var origins = ReadAllowedOrigins(configuration);
			if (origins.Length == 0)
			{
				return false;
			}

			services.AddCors(options => options.AddDefaultPolicy(policy => policy
				.WithOrigins(origins)
				.AllowAnyHeader()
				.AllowAnyMethod()
				// Browsers hide custom response headers from the page unless they are named here.
				.WithExposedHeaders(CorrelationId.Header)));
			return true;
		}
	}
}
