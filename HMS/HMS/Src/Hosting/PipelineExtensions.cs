using Common.Authorization;
using Common.Hosting;
using Microsoft.AspNetCore.Builder;

namespace Hms.Hosting
{
	public static class PipelineExtensions
	{
		/// <summary>The request pipeline shared by every API host. Order matters; see the comments.</summary>
		/// <param name="rateLimited">True for a host that registered AddSignUpRateLimiting.</param>
		public static WebApplication UseHmsPipeline(this WebApplication app, bool rateLimited = false)
		{
			// First, so the rate limits and logs below see the caller's address and not App Service's proxy.
			app.UseAppServiceClientIp(app.Configuration);
			if (app.Environment.IsDevelopment())
			{
				app.UseSwagger();
				app.UseSwaggerUI();
			}
			app.UseHttpsRedirection();
			if (FrontendCors.ReadAllowedOrigins(app.Configuration).Length > 0)
			{
				// Before authentication, so preflight OPTIONS requests are answered without a token.
				app.UseCors();
			}
			app.UseAuthentication();
			// After authentication, so the admin can be told apart from anonymous callers and isn't limited.
			if (rateLimited)
			{
				app.UseRateLimiter();
			}
			app.UseMiddleware<AdminAuditMiddleware>();
			app.UseAuthorization();

			app.MapControllers();
			return app;
		}
	}
}
