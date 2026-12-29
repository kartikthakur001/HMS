using System.Text.Json;
using Common.Caching;
using Common.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using PatientMicroservice.Commands;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace PatientMicroserviceTests.Repository
{
	/// <summary>
	/// A patient's details and their medical record live in one document that the patient and their doctors both save.
	/// These tests check that one person's save never silently undoes another's.
	/// </summary>
	public class PatientConcurrentEditTests
	{
		private static readonly DateTime RegisteredAt = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
		private const string NewPhone = "5550199";

		private readonly DbContextOptions<CosmosDbContext> _options =
			new DbContextOptionsBuilder<CosmosDbContext>().UseInMemoryDatabase("patients-" + Guid.NewGuid()).Options;
		private readonly CacheService _cache = new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
		private readonly Guid _patientId = Guid.NewGuid();

		public PatientConcurrentEditTests()
		{
			using var context = NewContext();
			var patient = new Patient(new PatientDetails
			{
				Name = "Asha Verma",
				DateOfBirth = new DateOnly(1990, 4, 12),
				Gender = Gender.female,
				ContactNumber = "5550100",
				Email = "asha@example.com",
				Address = "12 Hill Road",
				EmergencyContact = "5550101",
				MedicalHistory = "Asthma",
				Allergies = "Penicillin",
				BloodType = BloodType.B_Positive,
			})
			{
				PatientId = _patientId,
				// Present from the start: Cosmos keeps the record inside the patient's document, but the in-memory store
				// keeps a separate row, so only a change to an existing record can be lost in both.
				MedicalRecord = new MedicalRecord("Cold", "Fluids", new DateOnly(2026, 12, 2), "Clear"),
			};
			context.Entry(patient).Property("CreatedAt").CurrentValue = RegisteredAt;
			context.Patients.Add(patient);
			context.SaveChanges();
		}

		[Fact]
		public async Task AnEditStartedFromAStaleCachedCopy_KeepsWhatTheDoctorSaved()
		{
			var staleCopy = JsonSerializer.Serialize(await ReadStoredAsync());
			await DoctorRevisesMedicalRecordAsync();
			// A reader that loaded the patient before the doctor's save puts its old copy back after the save cleared the cache.
			await _cache.SetCacheDataAsync($"patient:{_patientId}", staleCopy);

			await PatientChangesPhoneAsync();

			var stored = await ReadStoredAsync();
			Assert.Equal(NewPhone, stored.ContactNumber);
			Assert.Equal("Bronchitis", stored.MedicalRecord?.Diagnosis);
			Assert.Equal(RegisteredAt, await ReadCreatedAtAsync());
		}

		private CosmosDbContext NewContext() => new(_options);

		private async Task PatientChangesPhoneAsync()
		{
			await using var context = NewContext();
			await PatientChangesPhoneAsync(context);
		}

		private Task PatientChangesPhoneAsync(CosmosDbContext context)
		{
			var command = new UpsertPatientCommand
			{
				Name = "Asha Verma",
				DateOfBirth = new DateOnly(1990, 4, 12),
				Gender = "female",
				ContactNumber = NewPhone,
				Email = "asha@example.com",
				Address = "12 Hill Road",
				EmergencyContact = "5550101",
				MedicalHistory = "Asthma",
				Allergies = "Penicillin",
				BloodType = "B_Positive",
			};
			command.SetId(_patientId);
			return new UpsertPatientCommandHandler(new PatientRepository(context, _cache)).Handle(command, CancellationToken.None);
		}

		private async Task DoctorRevisesMedicalRecordAsync()
		{
			await using var context = NewContext();
			await new AddMedicalRecordCommandHandler(null!, new PatientRepository(context, _cache)).Handle(
				new AddMedicalRecordCommand
				{
					PatientID = _patientId.ToString(),
					Diagnosis = "Bronchitis",
					Treatment = "Rest",
					DateOfVisit = new DateOnly(2026, 12, 20),
					TestResults = "Clear",
				},
				CancellationToken.None);
		}

		private async Task<DateTime> ReadCreatedAtAsync()
		{
			await using var context = NewContext();
			return await context.Patients.Where(p => p.PatientId == _patientId).Select(p => EF.Property<DateTime>(p, "CreatedAt")).SingleAsync();
		}

		private async Task<Patient> ReadStoredAsync()
		{
			await using var context = NewContext();
			return await context.Patients.AsNoTracking().SingleAsync(p => p.PatientId == _patientId);
		}
	}
}
