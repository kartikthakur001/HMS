using Microsoft.EntityFrameworkCore;

namespace DoctorMicroservice.Entities
{
	public class CosmosDbContext : DbContext
	{
		public DbSet<Doctor> Doctors { get; set; }

		public CosmosDbContext() { }

		// The Mono host passes options built from CosmosdbSettings; the standalone service still uses OnConfiguring.
		public CosmosDbContext(DbContextOptions<CosmosDbContext> options) : base(options) { }

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<Doctor>(entity =>
			{
				entity.ToContainer("Doctors");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.DoctorID); // Primary key configuration
				entity.OwnsMany(p => p.Schedules).HasKey(md => new { md.ScheduleID });
				entity.OwnsMany(p => p.BlockedTimes).HasKey(b => new { b.BlockedTimeID });
				// A hold's id is its appointment's, so it arrives already set.
				entity.OwnsMany(p => p.Holds, hold =>
				{
					hold.HasKey(h => new { h.AppointmentID });
					hold.Property(h => h.AppointmentID).ValueGeneratedNever();
				});
				entity.Property(p => p.DoctorID).ValueGeneratedOnAdd();
				// Booking a slot writes to this document; the ETag makes two bookings at once conflict.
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
