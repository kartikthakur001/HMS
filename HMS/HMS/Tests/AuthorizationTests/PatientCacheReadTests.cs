using Common.Caching;
using Common.Enums;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace AuthorizationTests
{
	/// <summary>A patient is read back from the cache as JSON, so every stored field must survive that round trip.</summary>
	public class PatientCacheReadTests
	{
		private readonly CacheService _cache = new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));

		private static Patient NewPatient()
		{
			var patient = new Patient(new PatientDetails
			{
				Name = "Asha Verma",
				DateOfBirth = new DateOnly(1990, 4, 12),
				Gender = (Gender)2,
				ContactNumber = "5550100",
				Email = "asha@example.com",
				Address = "12 Hill Road",
				EmergencyContact = "5550101",
				MedicalHistory = "Asthma",
				Allergies = "Penicillin",
				BloodType = BloodType.B_Positive,
			});
			patient.PatientId = Guid.NewGuid();
			return patient;
		}

		[Fact]
		public async Task A_cached_patient_keeps_every_field()
		{
			var stored = NewPatient();
			await _cache.SetCacheDataAsync($"patient:{stored.PatientId}", System.Text.Json.JsonSerializer.Serialize(stored));
			// The database is not touched on a cache hit, so none is needed here.
			var repository = new PatientRepository(null!, _cache);

			var read = await repository.GetByPatientIdAsync(stored.PatientId);

			Assert.Equivalent(stored, read, strict: true);
		}

		[Fact]
		public async Task A_cached_patient_list_keeps_every_field()
		{
			var stored = new List<Patient> { NewPatient() };
			await _cache.SetCacheDataAsync("patients", System.Text.Json.JsonSerializer.Serialize(stored));
			var repository = new PatientRepository(null!, _cache);

			var read = await repository.GetAllAsync();

			Assert.Equivalent(stored, read, strict: true);
		}
	}
}
