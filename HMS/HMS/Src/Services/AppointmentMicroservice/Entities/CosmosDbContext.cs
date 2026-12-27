using Microsoft.EntityFrameworkCore;


namespace AppointmentMicroservice.Entities
{
	public class CosmosDbContext :DbContext
	{
		public DbSet<Appointment> Appointments { get; set; }

		public CosmosDbContext() { }

		// The Mono host passes options built from CosmosdbSettings; the standalone service still uses OnConfiguring.
		public CosmosDbContext(DbContextOptions<CosmosDbContext> options) : base(options) { }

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

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			// Configure the Appointment entity
			modelBuilder.Entity<Appointment>(entity =>
			{
				// Map the entity to the "Appointments" container
				entity.ToContainer("Appointments");

				// Add a property for the creation date
				entity.Property<DateTime>("CreatedAt");

				// Set the primary key for the entity
				entity.HasKey(p => p.AppointmentID); 

				// Configure the AppointmentID property to be generated on add
				entity.Property(p => p.AppointmentID).ValueGeneratedOnAdd();

				// The outbox travels inside the appointment document (embedded array), so a status change and its
				// event are one atomic write. HasPendingEvents is a plain field so the dispatcher can filter on it.
				entity.OwnsMany(p => p.PendingEvents);
				entity.Navigation(p => p.PendingEvents).UsePropertyAccessMode(PropertyAccessMode.Field);

				// Saves carry the document's ETag, so the outbox dispatcher can't overwrite an edit made meanwhile.
				entity.UseETagConcurrency();
			});
		}
	}
}
