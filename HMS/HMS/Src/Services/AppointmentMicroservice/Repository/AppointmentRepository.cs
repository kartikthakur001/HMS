using AppointmentMicroservice.Entities;
using Microsoft.EntityFrameworkCore;
using Common.Caching;
using System.Text.Json;
namespace AppointmentMicroservice.Repository
{
	// Repository class for managing appointments
	public class AppointmentRepository : IAppointmentRepository
	{
		// Instance of CosmosDbContext for database operations
		private readonly CosmosDbContext _dbContext;

		// Instance of ICacheService for caching operations
		private readonly ICacheService _cacheService;

		// Constructor to initialize the repository with dependencies
		public AppointmentRepository(CosmosDbContext dbContext, ICacheService cacheService)
		{
			_dbContext = dbContext;
			_cacheService = cacheService;
		}

		// Method to add an appointment to the database
		public async Task<bool> AddEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(appointment).Property("CreatedAt").CurrentValue = DateTime.UtcNow;

			await _dbContext.Appointments.AddAsync(appointment, cancellationToken);
			await _dbContext.SaveChangesAsync(cancellationToken);

			_cacheService.ClearCache("appointment", appointment.AppointmentID);
			return true;
		}
		
		// Method to remove an appointment from the database 
		public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var ans = await _dbContext.Appointments.FindAsync(new object[] { id }, cancellationToken);
			if (ans is not null)
			{
				_dbContext.Appointments.Remove(ans);
				_cacheService.ClearCache("appointment", id);
				await _dbContext.SaveChangesAsync(cancellationToken);
			}
			else
			{
				throw new ArgumentNullException(nameof(id), "AppointmentID not Found");
			}
		}

		// Method to get all appointments from the database
		public async Task<List<Appointment>?> GetAllAppointmentsAsync(CancellationToken cancellationToken = default)
		{
			var cacheKey = $"appointments";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey, cancellationToken);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<List<Appointment>>(cachedDataString);
			}
			var data = await _dbContext.Appointments.ToListAsync(cancellationToken);
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData, cancellationToken);
			return data;
		}

		// Method to get an appointment by its ID from the database
		public async Task<Appointment?> GetByAppointmentIdAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var cacheKey = $"appointment:{id}";
			var cachedDataString = await _cacheService.GetCacheDataAsync<string>(cacheKey, cancellationToken);
			if (!string.IsNullOrEmpty(cachedDataString))
			{
				return JsonSerializer.Deserialize<Appointment>(cachedDataString);
			}
			var data = await _dbContext.Appointments.FindAsync(new object[] { id }, cancellationToken);
			var serializedData = JsonSerializer.Serialize(data);
			await _cacheService.SetCacheDataAsync<String>(cacheKey, serializedData, cancellationToken);
			return data;
		}

		// A cached copy is a detached System.Text.Json round trip: it has no ETag and no outbox, so saving it could
		// overwrite a newer document. Changes start from the database copy instead.
		public Task<Appointment?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
			_dbContext.Appointments.FirstOrDefaultAsync(a => a.AppointmentID == id, cancellationToken);

		public Task<List<Appointment>> GetByDoctorFromDatabaseAsync(Guid doctorId, CancellationToken cancellationToken = default) =>
			_dbContext.Appointments.AsNoTracking().Where(a => a.DoctorID == doctorId).ToListAsync(cancellationToken);

		// Method to update an appointment in the database
		public async Task<bool> UpdateEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default)
		{
			_dbContext.Appointments.Update(appointment);
			await _dbContext.SaveChangesAsync(cancellationToken);
			_cacheService.ClearCache("appointment", appointment.AppointmentID);
			return true;
		}
	}
}
