using Microsoft.EntityFrameworkCore;

namespace PatientMicroservice.Entities
{
	public class CosmosDbContext : DbContext
	{
		public DbSet<Patient> Patients { get; set; }

		public CosmosDbContext() { }

		// The Mono host passes options built from CosmosdbSettings; the standalone service still uses OnConfiguring.
		public CosmosDbContext(DbContextOptions<CosmosDbContext> options) : base(options) { }

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<Patient>(entity =>
			{
				entity.ToContainer("Patients");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.PatientId); // Primary key configuration
				entity.OwnsOne(p => p.Prescription).OwnsMany(k => k.MedicineDetails).HasKey(md => new { md.Medicine, md.DosageInstructions });
				// The Cosmos provider would embed it anyway; saying so lets other providers, such as the tests' in-memory one, build this model.
				entity.OwnsOne(p => p.MedicalRecord);
				entity.Property(p => p.PatientId).ValueGeneratedOnAdd();
				// The patient and their doctors all save this one document; the ETag makes two saves at once conflict.
				entity.UseETagConcurrency();
			});
		}

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			if (!optionsBuilder.IsConfigured)
			{
				optionsBuilder.UseCosmos(
					"https://localhost:8081", // Cosmos DB endpoint
					"C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==", // Cosmos DB key
					"HMS" // Cosmos DB database name
				);
			}
			base.OnConfiguring(optionsBuilder);
		}
	}
}
