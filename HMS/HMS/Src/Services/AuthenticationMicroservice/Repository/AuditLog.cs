using AuthenticationMicroservice.Entities;
using Common.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>
	/// Writes through its own scope, so saving an entry never saves whatever the request's context still tracks.
	/// </summary>
	public sealed class AuditLog(IServiceScopeFactory scopes, TimeProvider timeProvider) : IAuditLog
	{
		public async Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default)
		{
			using var scope = scopes.CreateScope();
			var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
			context.AuditEntries.Add(new AuditEntry
			{
				Id = Guid.NewGuid(),
				AtUtc = timeProvider.GetUtcNow().UtcDateTime,
				ActorId = record.ActorId,
				ImpersonatedUserId = record.ImpersonatedUserId,
				Method = record.Method,
				Path = record.Path,
				StatusCode = record.StatusCode,
			});
			await context.SaveChangesAsync(cancellationToken);
		}
	}
}
