using AuthenticationMicroservice.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AuthenticationMicroservice.Queries
{
	/// <summary>The newest audit entries, latest first.</summary>
	public sealed record GetActivityQuery : IRequest<List<AuditEntry>>;

	public sealed class GetActivityQueryHandler(CosmosDbContext context) : IRequestHandler<GetActivityQuery, List<AuditEntry>>
	{
		public const int MaxEntries = 200;

		public Task<List<AuditEntry>> Handle(GetActivityQuery request, CancellationToken cancellationToken) =>
			context.AuditEntries.AsNoTracking().OrderByDescending(e => e.AtUtc).Take(MaxEntries).ToListAsync(cancellationToken);
	}
}
