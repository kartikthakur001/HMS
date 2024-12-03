using Microsoft.EntityFrameworkCore;


namespace AppointmentMicroservice.Entities
{
	public class CosmosDbContext :DbContext
	{
		public DbSet<Appointment> Appointments { get; set; }
		public DbSet<Schedule> Schedules { get; set; }

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			if (!optionsBuilder.IsConfigured)
			{
				optionsBuilder.UseCosmos(
					"https://localhost:8081", // Cosmos DB endpoint
					"C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==", // Cosmos DB key
					"AppointmentData" // Cosmos DB database name
				);
			}

			base.OnConfiguring(optionsBuilder);
		}

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<Appointment>(entity =>
			{

				entity.ToContainer("Appointments");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.AppointmentID); 
				entity.Property(p => p.AppointmentID).ValueGeneratedOnAdd();
			});

			modelBuilder.Entity<Schedule>(entity =>
			{

				entity.ToContainer("Schedules");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.ScheduleID); 
				entity.Property(p => p.ScheduleID).ValueGeneratedOnAdd();
			});
		}
	}
}
