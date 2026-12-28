namespace AuthenticationMicroservice.Entities
{
	/// <summary>
	/// A stored audit record. It shares the Users container (EF Core's $type property keeps the two apart),
	/// so no new container has to be created in Cosmos DB.
	/// </summary>
	public class AuditEntry
	{
		public Guid Id { get; init; }
		public DateTime AtUtc { get; init; }
		public Guid? ActorId { get; init; }
		public Guid? ImpersonatedUserId { get; init; }
		public string Method { get; init; } = string.Empty;
		public string Path { get; init; } = string.Empty;
		public int StatusCode { get; init; }
	}
}
