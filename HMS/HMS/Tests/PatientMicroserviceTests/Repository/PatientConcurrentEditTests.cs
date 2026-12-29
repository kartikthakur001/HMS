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

		[Fact]
		public async Task WhenSomeoneElseSavesFirst_TheSecondSaveIsRefused_AndAReloadShowsTheirChange()
		{
			await using var context = NewContext();
			var repository = new PatientRepository(context, _cache);
			var patient = await repository.FindForUpdateAsync(_patientId);
			var staleCopy = JsonSerializer.Serialize(patient);
			await SomeoneElseChangesThePhoneAsync();
			await _cache.SetCacheDataAsync($"patient:{_patientId}", staleCopy);

			// Only the embedded record changes here, which alone would not make EF check the patient's ETag.
			patient!.MedicalRecord!.Update("Bronchitis", "Rest", new DateOnly(2026, 12, 20), "Clear");
			await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => repository.SaveChangesAsync(patient));

			await using var reload = NewContext();
			var shown = await new PatientRepository(reload, _cache).GetByPatientIdAsync(_patientId);
			Assert.Equal(NewPhone, shown?.ContactNumber);
		}

		[Fact]
		public async Task ACachedCopyCannotBeSaved()
		{
			await _cache.SetCacheDataAsync($"patient:{_patientId}", JsonSerializer.Serialize(await ReadStoredAsync()));
			await using var context = NewContext();
			var repository = new PatientRepository(context, _cache);
			var cached = await repository.GetByPatientIdAsync(_patientId);

			await Assert.ThrowsAsync<InvalidOperationException>(() => repository.SaveChangesAsync(cached!));
		}

		[Fact]
		public async Task APrescriptionCanBeReissued_KeepingDroppingAndAddingMedicines()
		{
			await PrescribeAsync(new MedicineDetail("Amoxicillin", DosageInstruction.BD), new MedicineDetail("Cetirizine", DosageInstruction.OD));
			await PrescribeAsync(new MedicineDetail("Cetirizine", DosageInstruction.OD), new MedicineDetail("Paracetamol", DosageInstruction.SOS));

			var medicines = (await ReadStoredAsync()).Prescription!.MedicineDetails!.Select(m => m.Medicine).Order();
			Assert.Equal(["Cetirizine", "Paracetamol"], medicines);
		}

		private CosmosDbContext NewContext() => new(_options);

		private async Task SomeoneElseChangesThePhoneAsync()
		{
			await using var context = NewContext();
			// Cosmos gives a document a new ETag on every write. The in-memory store doesn't, so it is set by hand.
			var patient = await context.Patients.SingleAsync(p => p.PatientId == _patientId);
			context.Entry(patient).Property("_etag").CurrentValue = "changed";
			await PatientChangesPhoneAsync(context);
		}

		private async Task PrescribeAsync(params MedicineDetail[] medicines)
		{
			await using var context = NewContext();
			var repository = new PatientRepository(context, _cache);
			var patient = await repository.FindForUpdateAsync(_patientId);
			var issued = new DateOnly(2026, 12, 21);
			if (patient!.Prescription is null)
			{
				patient.AddPrescription(new Prescription(Guid.NewGuid(), medicines.ToList(), issued));
			}
			else
			{
				patient.Prescription.Update(Guid.NewGuid(), medicines.ToList(), issued);
			}
			await repository.SaveChangesAsync(patient);
		}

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
