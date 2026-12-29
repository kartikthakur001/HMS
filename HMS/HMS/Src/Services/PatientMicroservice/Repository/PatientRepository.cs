using Microsoft.EntityFrameworkCore;
using PatientMicroservice.Entities;
using Common.Caching;
using System.Text.Json;

namespace PatientMicroservice.Repository
{
	public class PatientRepository : IPatientRepository
	{
		private readonly CosmosDbContext _dbContext;
		private readonly ICacheService _cacheService;

		public PatientRepository(CosmosDbContext dbContext, ICacheService cacheService)
		{
			_dbContext = dbContext;
			_cacheService = cacheService;
		}

		public async Task<Patient?> GetByPatientIdAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var cacheKey = $"patient:{id}";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey, cancellationToken);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<Patient>(cachedDataString);
			}
			var patient = await _dbContext.Patients.FindAsync(new object[] { id }, cancellationToken);
			var serializedData = JsonSerializer.Serialize(patient);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData, cancellationToken);
			return patient;
		}

		public async Task<List<Patient>?> GetAllAsync(CancellationToken cancellationToken = default)
		{
			var cacheKey = $"patients";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey, cancellationToken);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<List<Patient>>(cachedDataString);
			}
			var patients = await _dbContext.Patients.ToListAsync(cancellationToken);
			var serializedData = JsonSerializer.Serialize(patients);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData, cancellationToken);
			return patients;
		}

		public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var patient = await _dbContext.Patients.FindAsync(new object[] { id }, cancellationToken);
			if (patient is not null)
			{
				_dbContext.Patients.Remove(patient);
				await _dbContext.SaveChangesAsync(cancellationToken);
				// Cleared after the save: clearing first would let a read in between cache the deleted patient again.
				_cacheService.ClearCache("patient", id);
			}
			else
			{
				throw new ArgumentNullException(nameof(id), "PatientID not Found");
			}
		}

		// A cached copy is a detached JSON round trip: it has no ETag and no CreatedAt, so saving it could overwrite a
		// newer document. Changes start from the database copy instead.
		public Task<Patient?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
			_dbContext.Patients.FirstOrDefaultAsync(p => p.PatientId == id, cancellationToken);

		public async Task SaveChangesAsync(Patient patient, CancellationToken cancellationToken = default)
		{
			var entry = _dbContext.Entry(patient);
			if (entry.State == EntityState.Detached)
			{
				// Without its ETag the save would skip the check and overwrite whatever is stored.
				throw new InvalidOperationException($"Only a patient read with {nameof(FindForUpdateAsync)} can be saved.");
			}

			// Changes to the prescription or medical record alone would skip the ETag check on the patient's document.
			entry.State = EntityState.Modified;
			try
			{
				await _dbContext.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				// The caller is told to reload, so the reload must not be answered with an old cached copy.
				_cacheService.ClearCache("patient", patient.PatientId);
				throw;
			}

			_cacheService.ClearCache("patient", patient.PatientId);
		}

		public async Task<bool> AddEntitiesAsync(Patient patient, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(patient).Property("CreatedAt").CurrentValue = DateTime.UtcNow;

			await _dbContext.Patients.AddAsync(patient, cancellationToken);

			await _dbContext.SaveChangesAsync(cancellationToken);

			_cacheService.ClearCache("patient", patient.PatientId);

			return true;
		}
	}
}
