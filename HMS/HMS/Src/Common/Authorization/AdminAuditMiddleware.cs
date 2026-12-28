using Common.Auditing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Common.Authorization
{
	/// <summary>
	/// Writes one audit log line for every write request (anything but GET, HEAD, OPTIONS) made by the admin,
	/// whether directly (adding a doctor, assigning a role, removing a record) or through an impersonation
	/// token, in which case it names both the admin and the user being impersonated.
	/// With Impersonation:AllowWrites=false it refuses impersonated writes with 403 instead,
	/// turning impersonation into view-only.
	/// Must run after UseAuthentication so the token's claims are available.
	/// </summary>
	public class AdminAuditMiddleware
	{
		public const string AllowImpersonatedWritesKey = "Impersonation:AllowWrites";

		private readonly RequestDelegate _next;
		private readonly ILogger<AdminAuditMiddleware> _logger;
		private readonly bool _allowImpersonatedWrites;

		public AdminAuditMiddleware(RequestDelegate next, ILogger<AdminAuditMiddleware> logger, IConfiguration configuration)
		{
			_next = next;
			_logger = logger;
			_allowImpersonatedWrites = configuration.GetValue(AllowImpersonatedWritesKey, defaultValue: true);
		}

		public async Task InvokeAsync(HttpContext context)
		{
			// The notifications hub is push-only (clients can call nothing on it), but its handshake is a POST.
			// Treat it as a read so an impersonating admin still sees the person's live notices.
			if (IsReadOnlyMethod(context.Request.Method) || context.Request.Path.StartsWithSegments(Notifications.NotificationsHub.Path))
			{
				await _next(context);
				return;
			}

			var user = context.User;
			var userId = user.GetUserId();
			var impersonatorId = user.GetImpersonatorId();

			if (impersonatorId is not null)
			{
				var role = user.FindFirst(AppClaims.Role)?.Value;

				if (!_allowImpersonatedWrites)
				{
					_logger.LogWarning(
						"Admin audit: refused write by admin {AdminId} impersonating user {UserId} ({Role}): {Method} {Path}",
						impersonatorId, userId, role, context.Request.Method, context.Request.Path);
					context.Response.StatusCode = StatusCodes.Status403Forbidden;
					await StoreAsync(context, impersonatorId, userId);
					return;
				}

				await _next(context);

				_logger.LogWarning(
					"Admin audit: admin {AdminId} impersonating user {UserId} ({Role}): {Method} {Path} -> {StatusCode}",
					impersonatorId, userId, role, context.Request.Method, context.Request.Path, context.Response.StatusCode);
				await StoreAsync(context, impersonatorId, userId);
				return;
			}

			await _next(context);

			if (user.IsAdmin())
			{
				_logger.LogWarning(
					"Admin audit: admin {AdminId}: {Method} {Path} -> {StatusCode}",
					userId, context.Request.Method, context.Request.Path, context.Response.StatusCode);
				await StoreAsync(context, userId, impersonatedUserId: null);
			}
		}

		// The request has already happened, so a failure to store it is logged and never changes the response.
		private async Task StoreAsync(HttpContext context, Guid? actorId, Guid? impersonatedUserId)
		{
			if (context.RequestServices?.GetService(typeof(IAuditLog)) is not IAuditLog auditLog)
			{
				return;
			}

			try
			{
				var record = new AuditRecord(actorId, impersonatedUserId, context.Request.Method, context.Request.Path.ToString(), context.Response.StatusCode);
				await auditLog.RecordAsync(record, CancellationToken.None);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Admin audit: could not store the entry for {Method} {Path}", context.Request.Method, context.Request.Path);
			}
		}

		private static bool IsReadOnlyMethod(string method) =>
			HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
	}
}
