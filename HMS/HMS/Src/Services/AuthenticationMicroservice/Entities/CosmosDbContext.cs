using Microsoft.EntityFrameworkCore;

namespace AuthenticationMicroservice.Entities
{
	public class CosmosDbContext : DbContext
	{
		public DbSet<User> Users { get; set; }

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			if (!optionsBuilder.IsConfigured)
			{
				optionsBuilder.UseCosmos(
					"https://localhost:8081", // Cosmos DB endpoint
					"C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==", // Cosmos DB key
					"User" // Cosmos DB database name
				);
			}

			base.OnConfiguring(optionsBuilder);
		}

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<User>(entity =>
			{

				entity.ToContainer("Users");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.Id); // Primary key configuration
				entity.Property(p => p.Id).ValueGeneratedOnAdd();
			});
		}
	}
}