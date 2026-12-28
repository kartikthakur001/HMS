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

			await _dbContext.Doctors.AddAsync(doctor, cancellationToken);
			await _dbContext.SaveChangesAsync(cancellationToken);

			_cacheService.ClearCache("doctor", doctor.DoctorID);

			return true;
		}

		public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var ans = await _dbContext.Doctors.FindAsync(new object[] { id }, cancellationToken);
			_cacheService.ClearCache("doctor", id);
			if (ans is not null)
			{
				_dbContext.Doctors.Remove(ans);
				await _dbContext.SaveChangesAsync(cancellationToken);
			}
			else
			{
				throw new ArgumentNullException(nameof(id), "DoctorId:{id} could not be found");
			}
		}

		public async Task<List<Doctor>?> GetAllAsync(CancellationToken cancellationToken = default)
		{
			var cacheKey = $"doctors";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey, cancellationToken);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<List<Doctor>>(cachedDataString);
			}
			var data = await _dbContext.Doctors.ToListAsync(cancellationToken);
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData, cancellationToken);
			return data;
		}

		public async Task<Doctor?> GetByDoctorIdAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var cacheKey = $"doctor:{id}";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey, cancellationToken);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<Doctor>(cachedDataString);
			}
			var data = await _dbContext.Doctors.FindAsync(new object[] { id }, cancellationToken);
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData, cancellationToken);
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

		public Task<Doctor?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
			_dbContext.Doctors.FirstOrDefaultAsync(d => d.DoctorID == id, cancellationToken);

		public async Task SaveChangesAsync(Doctor doctor, CancellationToken cancellationToken = default)
		{
			// Changes to owned records alone would skip the ETag check on the doctor's document.
			_dbContext.Entry(doctor).State = EntityState.Modified;
			await _dbContext.SaveChangesAsync(cancellationToken);
			_cacheService.ClearCache("doctor", doctor.DoctorID);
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

