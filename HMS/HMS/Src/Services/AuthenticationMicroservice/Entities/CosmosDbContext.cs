using Microsoft.EntityFrameworkCore;

namespace AuthenticationMicroservice.Entities
{
	public class CosmosDbContext : DbContext
	{
		public DbSet<User> Users { get; set; }

		public DbSet<AuditEntry> AuditEntries { get; set; }

		public CosmosDbContext() { }

		// Lets tests supply another provider; at runtime OnConfiguring still selects Cosmos DB.
		public CosmosDbContext(DbContextOptions<CosmosDbContext> options) : base(options) { }

		// Configure the options builder to use Cosmos DB
		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			// Check if the options builder is not configured
			if (!optionsBuilder.IsConfigured)
			{
				// Configure the options builder to use Cosmos DB
				optionsBuilder.UseCosmos(
					"https://localhost:8081", // Cosmos DB endpoint
					"C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==", // Cosmos DB key
					"HMS" // Cosmos DB database name
				);
			}

			// Call the base class's OnConfiguring method
			base.OnConfiguring(optionsBuilder);
		}

		// Configure the model builder to map entities to Cosmos DB containers
		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<AuditEntry>(entity =>
			{
				entity.ToContainer("Users");
				entity.HasKey(e => e.Id);
			});

			// Configure the User entity
			modelBuilder.Entity<User>(entity =>
			{
				// Map the entity to the "Users" container
				entity.ToContainer("Users");

				// An invite link used twice at once, or resent while being used, must have one winner.
				entity.UseETagConcurrency();

				// Add a property for the creation date
				entity.Property<DateTime>("CreatedAt");

				// Configure the primary key
				entity.HasKey(p => p.Id);

				// Configure the Id property to be generated on add
				entity.Property(p => p.Id).ValueGeneratedOnAdd();

				// Keep the JSON field name documents were written with before hashing, so no data migration is needed.
				entity.Property(p => p.PasswordHash).ToJsonProperty("Password");
			});
		}
	}
}