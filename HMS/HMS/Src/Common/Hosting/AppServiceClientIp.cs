using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace Common.Hosting
{
	/// <summary>
	/// On Azure App Service, takes the caller's address from the last X-Forwarded-For entry, which the App Service
	/// front end adds. Entries a caller sends itself sit to the left of it and are ignored.
	/// </summary>
	/// <remarks>
	/// Trusting the header is only safe because requests can reach the app through that front end alone, so this does
	/// nothing anywhere else. It also does nothing when ASPNETCORE_FORWARDEDHEADERS_ENABLED is true: the host then
	/// already reads one entry, and reading a second would pick up one the caller wrote.
	/// </remarks>
	public static class AppServiceClientIp
	{
		public static bool ShouldReadForwardedFor(IConfiguration configuration) =>
			!string.IsNullOrEmpty(configuration["WEBSITE_SITE_NAME"])
			&& !string.Equals(configuration["FORWARDEDHEADERS_ENABLED"], "true", StringComparison.OrdinalIgnoreCase);

		public static void UseAppServiceClientIp(this IApplicationBuilder app, IConfiguration configuration)
		{
			if (!ShouldReadForwardedFor(configuration))
			{
				return;
			}

			var options = new ForwardedHeadersOptions
			{
				ForwardedHeaders = ForwardedHeaders.XForwardedFor,
				ForwardLimit = 1,
			};
			// App Service publishes no fixed proxy address to list here.
			options.KnownProxies.Clear();
			options.KnownIPNetworks.Clear();
			app.UseForwardedHeaders(options);
		}
	}
}
