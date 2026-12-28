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
				_cacheService.ClearCache("patient", id);
				await _dbContext.SaveChangesAsync(cancellationToken);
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
			_cacheService.ClearCache("patient", patient.PatientId);
			return true;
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
