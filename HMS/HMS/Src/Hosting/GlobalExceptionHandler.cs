using Common.Hosting;
using Common.Scheduling;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Hms.Hosting
{
	/// <summary>
	/// Turns every exception no controller caught into a problem+json answer that says what the caller can do and
	/// carries a correlation id. The exception itself goes only to the log, next to the same id.
	/// </summary>
	public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
	{
		public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
		{
			var correlationId = CorrelationId.Of(httpContext);
			var problem = Describe(exception, correlationId);
			problem.Extensions["correlationId"] = correlationId;

			// Since .NET 10 the middleware logs nothing once a handler returns true, so this is the only record.
			var level = problem.Status >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning;
			logger.Log(level, exception, "Request failed with {StatusCode}: {Method} {Path}, correlation id {CorrelationId}",
				problem.Status, httpContext.Request.Method, httpContext.Request.Path, correlationId);

			httpContext.Response.StatusCode = problem.Status!.Value;
			httpContext.Response.Headers[CorrelationId.Header] = correlationId;
			await httpContext.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, "application/problem+json", cancellationToken);
			return true;
		}

		// Only exception types whose message is written for the caller may pass it on. Everything else is generic.
		private static ProblemDetails Describe(Exception exception, string correlationId) => exception switch
		{
			BookingRefusedException refused => new ProblemDetails
			{
				Status = StatusCodes.Status409Conflict,
				Title = refused.Message,
			},
			// 400 even for "not found": ClientService reads a 404 as "not there yet" and polls for 10 minutes.
			ValidationException invalid => new ValidationProblemDetails(ErrorsByField(invalid))
			{
				Status = StatusCodes.Status400BadRequest,
				Title = "The request can't be accepted.",
			},
			// Thrown by the server itself, for example for a body over the size limit; it knows the right 4xx.
			BadHttpRequestException bad => new ProblemDetails
			{
				Status = bad.StatusCode,
				Title = "The request can't be read.",
			},
			_ => new ProblemDetails
			{
				Status = StatusCodes.Status500InternalServerError,
				Title = "Something went wrong on our side.",
				Detail = $"Something went wrong on our side. Try again; if it keeps failing, report reference {correlationId}.",
			},
		};

		private static Dictionary<string, string[]> ErrorsByField(ValidationException invalid) =>
			invalid.Errors
				.GroupBy(error => error.PropertyName, error => error.ErrorMessage)
				.ToDictionary(field => field.Key, field => field.ToArray());
	}
}
