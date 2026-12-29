using System.Diagnostics.Metrics;
using System.Threading.Channels;

namespace AuthenticationMicroservice.Passwords
{
	/// <summary>
	/// Reset requests waiting to be handled. The endpoint only adds an email here, so it answers in the same time whether
	/// or not the account exists.
	/// </summary>
	/// <remarks>
	/// In memory: requests still waiting when the app stops are lost, and the person has to ask again. That is accepted
	/// here because the alternative is a stored queue for an email that is only useful for an hour.
	/// </remarks>
	public sealed class PasswordResetQueue
	{
		public const int Capacity = 100;

		private readonly Channel<string> _emails = Channel.CreateBounded<string>(new BoundedChannelOptions(Capacity) { SingleReader = true });

		/// <returns>False when the queue is full.</returns>
		public bool TryAdd(string email) => _emails.Writer.TryWrite(email);

		public IAsyncEnumerable<string> ReadAllAsync(CancellationToken cancellationToken) => _emails.Reader.ReadAllAsync(cancellationToken);
	}

	/// <summary>Sends the queued reset links, one at a time. A failure affects that one request only.</summary>
	public sealed class PasswordResetWorker(PasswordResetQueue queue, IServiceScopeFactory scopes, ILogger<PasswordResetWorker> logger) : BackgroundService
	{
		private static readonly Meter Meter = new("HMS.Auth");
		private static readonly Counter<long> Handled = Meter.CreateCounter<long>(
			"auth.password_reset.requests", description: "Reset requests handled, tagged by outcome.");

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			await foreach (var email in queue.ReadAllAsync(stoppingToken))
			{
				var outcome = await HandleAsync(email, stoppingToken);
				Handled.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
			}
		}

		private async Task<string> HandleAsync(string email, CancellationToken stoppingToken)
		{
			try
			{
				await using var scope = scopes.CreateAsyncScope();
				var resets = scope.ServiceProvider.GetRequiredService<PasswordResets>();
				return (await resets.IssueAsync(email, stoppingToken)).ToString();
			}
			catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
			{
				logger.LogError(ex, "A password reset request failed; no link was sent");
				return "Error";
			}
		}
	}
}
