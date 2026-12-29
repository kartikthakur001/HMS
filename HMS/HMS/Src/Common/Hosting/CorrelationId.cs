using System.Diagnostics;

namespace Common.Hosting
{
	/// <summary>The id a caller can quote from an error answer to find the matching log line.</summary>
	public static class CorrelationId
	{
		public const string Header = "X-Correlation-ID";

		/// <summary>The W3C trace id: always 32 hex digits, so safe to log even when the caller sent it in traceparent.</summary>
		public static string Of(HttpContext context) => Activity.Current?.TraceId.ToHexString() ?? context.TraceIdentifier;
	}
}
