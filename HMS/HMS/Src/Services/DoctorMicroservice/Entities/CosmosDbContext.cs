using Microsoft.EntityFrameworkCore;

namespace DoctorMicroservice.Entities
{
	public class CosmosDbContext : DbContext
	{
		public DbSet<Doctor> Doctors { get; set; }

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<Doctor>(entity =>
			{
				entity.ToContainer("Doctors");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.DoctorID); // Primary key configuration
				entity.OwnsMany(p => p.Schedules).HasKey(md => new { md.StartTime, md.EndTime });
				entity.Property(p => p.DoctorID).ValueGeneratedOnAdd();
			});
		}
		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			if (!optionsBuilder.IsConfigured)
			{
				optionsBuilder.UseCosmos(
					"https://localhost:8081", // Cosmos DB endpoint
					"C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==", // Cosmos DB key
					"DoctorsData" // Cosmos DB database name
				);
			}
			base.OnConfiguring(optionsBuilder);
		}
	}
}
