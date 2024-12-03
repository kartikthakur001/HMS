using MediatR;
using Microsoft.EntityFrameworkCore;
using PatientMicroservice.Entities;
using Common.Caching;
using System.Text.Json;



namespace PatientMicroservice.Interfaces
{
	public class PatientRepository:IPatientRepository
	{
		private readonly CosmosDbContext _dbContext;
		private readonly IMediator _mediator;
		private readonly ICacheService _cacheService;

		public PatientRepository(CosmosDbContext dbContext, IMediator mediator,ICacheService cacheService)
		{
			_dbContext = dbContext;
			_mediator = mediator;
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
        var data = await _dbContext.Patients.Where(x => x.PatientId == id).FirstOrDefaultAsync();
        var serializedData = JsonSerializer.Serialize(data);
        await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
        return data;
		}

		public async Task<List<Patient>> GetAllAsync()
		{
		var cacheKey = $"patients";
        var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
        if (!string.IsNullOrEmpty(cachedDataString))
        {
            return JsonSerializer.Deserialize<List<Patient>>(cachedDataString);
        }
        var data = await _dbContext.Patients.ToListAsync();
        var serializedData = JsonSerializer.Serialize(data);
        await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
        return data;
		}

		public async Task DeleteAsync(Guid id)
		{
			var ans = await _dbContext.Patients.Where(s => s.PatientId == id).FirstOrDefaultAsync();
            ClearCache(id);
			if (ans is not null)
			{
				_dbContext.Patients.Remove(ans);
				await _dbContext.SaveChangesAsync();
			}
			else
			{
				throw new Exception("PatientID not Found");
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
		var cacheKey1 = $"patients:{Id}";
        var cacheKey2 = $"patients";
		_cacheService.RemoveData(cacheKey1);
		_cacheService.RemoveData(cacheKey2);
	 }
	}
}
