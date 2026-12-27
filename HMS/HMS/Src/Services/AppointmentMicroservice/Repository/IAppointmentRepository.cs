using AppointmentMicroservice.Entities;

namespace AppointmentMicroservice.Repository
{
	public interface IAppointmentRepository
	{
		Task<Appointment?> GetByAppointmentIdAsync(Guid id);

		/// <summary>Reads from the database, never the cache, and tracks the result: use before changing an appointment.</summary>
		Task<Appointment?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

		Task<List<Appointment>?> GetAllAppointmentsAsync();

		Task DeleteAsync(Guid id);

		Task<bool> UpdateEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default);
	}
}
