using System.Text.Json;
using Common.Caching;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;


namespace DoctorMicroservice.Repository
{
	public class DoctorRepository : IDoctorRepository
	{
		private readonly CosmosDbContext _dbContext;
		private readonly ICacheService _cacheService;

		public DoctorRepository(CosmosDbContext dbContext, IMediator mediator, ICacheService cacheService)
		{
			_dbContext = dbContext;
			_cacheService = cacheService;
		}
		public async Task<bool> AddEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(doctor).Property("CreatedAt").CurrentValue = DateTime.UtcNow;

			await _dbContext.Doctors.AddAsync(doctor);
			await _dbContext.SaveChangesAsync(cancellationToken);

			_cacheService.ClearCache("doctor", doctor.DoctorID);

			return true;
		}

		public async Task DeleteAsync(Guid id)
		{
			var ans = await _dbContext.Doctors.FindAsync(id);
			_cacheService.ClearCache("doctor", id);
			if (ans is not null)
			{
				_dbContext.Doctors.Remove(ans);
				await _dbContext.SaveChangesAsync();
			}
			else
			{
				throw new ArgumentNullException(nameof(id), "DoctorId:{id} could not be found");
			}
		}

		public async Task<List<Doctor>?> GetAllAsync()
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
			var data = await _dbContext.Doctors.FindAsync(id);
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return data;
		}

		public async Task<bool> SetHospitalLocationAsync(SetHospitalLocationCommand location, CancellationToken cancellationToken = default)
		{
			// Reads the database, not the cache, so the write keeps the ETag check and can't restore stale data.
			var doctor = await _dbContext.Doctors.FindAsync(new object[] { location.DoctorID }, cancellationToken);
			if (doctor is null) return false;

			doctor.SetHospitalLocation(location.Latitude, location.Longitude, location.City, location.PinCode);
			await _dbContext.SaveChangesAsync(cancellationToken);
			_cacheService.ClearCache("doctor", location.DoctorID);
			return true;
		}

		public async Task<bool> UpdateEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default)
		{
			_dbContext.Doctors.Update(doctor);
			await _dbContext.SaveChangesAsync(cancellationToken);
			_cacheService.ClearCache("doctor", doctor.DoctorID);
			return true;
		}
	}
}

