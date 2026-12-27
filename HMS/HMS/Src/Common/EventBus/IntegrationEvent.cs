namespace Common.EventBus
{
	/// <summary>
	/// A fact one service tells the others about, after it happened. Handlers must be idempotent:
	/// delivery is at least once, so the same <see cref="Id"/> can arrive more than once.
	/// </summary>
	public abstract record IntegrationEvent
	{
		public Guid Id { get; init; } = Guid.NewGuid();

		public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
	}
}
