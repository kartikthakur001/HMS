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

		public async Task<Patient?> GetByPatientIdAsync(Guid id)
		{
			var cacheKey = $"patient:{id}";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<Patient>(cachedDataString);
			}
			var patient = await _dbContext.Patients.FindAsync(id);
			var serializedData = JsonSerializer.Serialize(patient);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return patient;
		}

		public async Task<List<Patient>?> GetAllAsync()
		{
			var cacheKey = $"patients";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<List<Patient>>(cachedDataString);
			}
			var patients = await _dbContext.Patients.ToListAsync();
			var serializedData = JsonSerializer.Serialize(patients);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return patients;
		}

		public async Task DeleteAsync(Guid id)
		{
			var patient = await _dbContext.Patients.FindAsync(id);
			if (patient is not null)
			{
				_dbContext.Patients.Remove(patient);
				ClearCache(id);
				await _dbContext.SaveChangesAsync();
			}
			else
			{
				throw new ArgumentNullException(nameof(id), "PatientID not Found");
			}
		}

		public async Task<bool> UpdateEntitiesAsync(Patient patient, CancellationToken cancellationToken = default)
		{
			_dbContext.Patients.Update(patient);
			await _dbContext.SaveChangesAsync(cancellationToken);
			ClearCache(patient.PatientId);
			return true;
		}

		public async Task<bool> AddEntitiesAsync(Patient patient, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(patient).Property("CreatedAt").CurrentValue = DateTime.UtcNow;

			await _dbContext.Patients.AddAsync(patient);

			await _dbContext.SaveChangesAsync(cancellationToken);

			ClearCache(patient.PatientId);

			return true;
		}

		private void ClearCache(Guid Id)
		{
			var cacheKey1 = $"patient:{Id}";
			var cacheKey2 = $"patients";
			_cacheService.RemoveData(cacheKey1);
			_cacheService.RemoveData(cacheKey2);
		}
	}
}
