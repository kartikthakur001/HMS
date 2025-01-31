using Microsoft.EntityFrameworkCore;

namespace Common.EventBus.IntegrationEventLogsEF
{
    public class IntegrationEventLogContext : DbContext
    {
        public DbSet<IntegrationEventLogEntry> IntegrationEventLogs { get; set; }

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
            modelBuilder.Entity<IntegrationEventLogEntry>(entity =>
            {
                // Map the entity to the "Appointments" container
                entity.ToContainer("IntegrationEventLogs");

                // Add a property for the creation date
                entity.Property<DateTime>("CreatedAt");

                // Set the primary key for the entity
                entity.HasKey(p => p.EventId);

                // Configure the AppointmentID property to be generated on add
                entity.Property(p => p.EventId).ValueGeneratedOnAdd();
            });
        }
    }

}