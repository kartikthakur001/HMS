using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace PatientMicroservice.Entities
{
	public class CosmosDbContext:DbContext
	{
		
		public  DbSet<Patient>? Patients { get; set; }
		public  DbSet<Prescription>? Prescriptions { get; set; }
		public  DbSet<MedicalRecord>? MedicalRecords { get; set; }

		protected override void OnModelCreating(ModelBuilder builder)
		{
			builder.Entity<Patient>(entity =>
			{

				entity.ToContainer("Patients");
				entity.Ignore("DomainEvents");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.PatientId); // Primary key configuration
				entity.Property(p => p.PatientId).ValueGeneratedOnAdd();
			});

			builder.Entity<Prescription>(entity =>
			{

				entity.ToContainer("Prescriptions");
				entity.Ignore("DomainEvents");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.PrescriptionId); // Primary key configuration
				entity.Property(p => p.PrescriptionId).ValueGeneratedOnAdd();
			});

			builder.Entity<MedicalRecord>(entity =>
			{

				entity.ToContainer("MedicalRecords");
				entity.Ignore("DomainEvents");
				entity.Property<DateTime>("CreatedAt");
				entity.HasKey(p => p.RecordId); // Primary key configuration
				entity.Property(p => p.RecordId).ValueGeneratedOnAdd();
			});

		}

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			if (!optionsBuilder.IsConfigured)
			{
				optionsBuilder.UseCosmos(
					"https://localhost:8081", // Cosmos DB endpoint
					"C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==", // Cosmos DB key
					"PatientsData" // Cosmos DB database name
				);
			}
			base.OnConfiguring(optionsBuilder);
		}
	}
}
