namespace Common.Auditing
{
	/// <summary>One write request made by the admin, directly or while impersonating someone.</summary>
	public sealed record AuditRecord(Guid? ActorId, Guid? ImpersonatedUserId, string Method, string Path, int StatusCode);

	/// <summary>Keeps <see cref="AuditRecord"/>s so the admin can read them back.</summary>
	public interface IAuditLog
	{
		Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default);
	}
}
