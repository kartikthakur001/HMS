using Microsoft.EntityFrameworkCore;

namespace Common.Hosting
{
	/// <summary>The Cosmos DB containers a set of EF Core contexts maps to, read from their models.</summary>
	public static class CosmosContainers
	{
		/// <summary>The partition key path EF Core gives a container whose entity types configure none.</summary>
		public const string DefaultPartitionKeyPath = "/__partitionKey";

		/// <summary>Every container mapped by the given contexts, sorted, from their EF models rather than a hand-kept list.</summary>
		public static IReadOnlyList<string> Names(IEnumerable<DbContext> contexts) =>
			contexts
				.SelectMany(context => context.Model.GetEntityTypes())
				.Where(entityType => !entityType.IsOwned())
				.Select(entityType => entityType.GetContainer())
				.OfType<string>()
				.Distinct(StringComparer.Ordinal)
				.Order(StringComparer.Ordinal)
				.ToList();
	}
}
