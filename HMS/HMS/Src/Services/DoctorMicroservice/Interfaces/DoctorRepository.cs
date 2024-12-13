using System.Text.Json;
using Common.Caching;
using DoctorMicroservice.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;


namespace DoctorMicroservice.Interfaces
{
	public class DoctorRepository : IDoctorRepository
	{
		private readonly CosmosDbContext _dbContext;
		private readonly IMediator _mediator;
		private readonly ICacheService _cacheService;

		public DoctorRepository(CosmosDbContext dbContext, IMediator mediator, ICacheService cacheService)
		{
			_dbContext = dbContext;
			_mediator = mediator;
			_cacheService = cacheService;
		}
		public async Task<bool> AddEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(doctor).Property("CreatedAt").CurrentValue = DateTime.UtcNow;

			await _dbContext.Doctors.AddAsync(doctor);

			await _dbContext.SaveChangesAsync(cancellationToken);

			ClearCache(doctor.DoctorID);
			return true;
		}

		public async Task DeleteAsync(Guid id)
		{
			var ans = await _dbContext.Doctors.Where(s => s.DoctorID == id).FirstOrDefaultAsync();
            ClearCache(id);
			if (ans is not null)
			{
				_dbContext.Doctors.Remove(ans);
				await _dbContext.SaveChangesAsync();
			}
			else
			{
				throw new ArgumentNullException(nameof(id),"DoctorId:{id} could not be found");
			}
		}

		public async Task<List<Doctor>> GetAllAsync()
		{
			var cacheKey = $"doctors";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<List<Doctor>>(cachedDataString);
			}
			var data = await _dbContext.Doctors.ToListAsync();
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return data;
		}

		public async Task<Doctor?> GetByDoctorIdAsync(Guid id)
		{
			var cacheKey = $"doctor:{id}";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<Doctor>(cachedDataString);
			}
			var data = await _dbContext.Doctors.Where(x => x.DoctorID == id).FirstOrDefaultAsync();
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return data;
		}

		public async Task<bool> UpdateEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default)
		{
			_dbContext.Doctors.Update(doctor);
			await _dbContext.SaveChangesAsync(cancellationToken);
			ClearCache(doctor.DoctorID);
			return true;
		}

     private void ClearCache(Guid Id)
	 {
		var cacheKey1 = $"doctor:{Id}";
        var cacheKey2 = $"doctors";
		_cacheService.RemoveData(cacheKey1);
		_cacheService.RemoveData(cacheKey2);
	 }

	}
}

