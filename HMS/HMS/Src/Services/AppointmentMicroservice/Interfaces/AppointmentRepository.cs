using AppointmentMicroservice.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PatientClient;
using Common.Caching;
using System.Text.Json;
namespace AppointmentMicroservice.Interfaces
{
	public class AppointmentRepository : IAppointmentRepository
	{
		private readonly CosmosDbContext _dbContext;
		private readonly IMediator _mediator;

		private readonly ICacheService _cacheService;

		public AppointmentRepository(CosmosDbContext dbContext, IMediator mediator, ICacheService cacheService)
		{
			_dbContext = dbContext;
			_mediator = mediator;

			_cacheService = cacheService;
		}
		public async Task<bool> AddEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(appointment).Property("CreatedAt").CurrentValue = DateTime.UtcNow;
			await _dbContext.Appointments.AddAsync(appointment);
			await _dbContext.SaveChangesAsync(cancellationToken);
			ClearCache(appointment.AppointmentID);
			return true;
		}

		public async Task DeleteAsync(Guid id)
		{
			var ans = await _dbContext.Appointments.Where(s => s.AppointmentID == id).FirstOrDefaultAsync();

			if (ans is not null)
			{
				_dbContext.Appointments.Remove(ans);
				ClearCache(id);
				await _dbContext.SaveChangesAsync();
			}
			else
			{
				throw new Exception("AppointmentID not Found");
			}
		}

		public async Task<List<Appointment>> GetAllAppointmentsAsync()
		{
			var cacheKey = $"appointments";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<List<Appointment>>(cachedDataString);
			}
			var data = await _dbContext.Appointments.ToListAsync();
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return data;
		}

		public async Task<Appointment?> GetByAppointmentIdAsync(Guid id)
		{
			var cacheKey = $"appointment:{id}";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<Appointment>(cachedDataString);
			}
			var data = await _dbContext.Appointments.Where(x => x.AppointmentID == id).FirstOrDefaultAsync();
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData);
			return data;
		}

		public async Task<bool> UpdateEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default)
		{
			_dbContext.Appointments.Update(appointment);
			await _dbContext.SaveChangesAsync(cancellationToken);
			ClearCache(appointment.AppointmentID);
			return true;
		}

		private void ClearCache(Guid Id)
		{
			var cacheKey1 = $"appointment:{Id}";
			var cacheKey2 = $"appointments";
			_cacheService.RemoveData(cacheKey1);
			_cacheService.RemoveData(cacheKey2);
		}
	}
}
