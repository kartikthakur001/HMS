using AppointmentMicroservice.Entities;

namespace AppointmentMicroservice.Repository
{
	public interface IAppointmentRepository
	{
		Task<Appointment?> GetByAppointmentIdAsync(Guid id, CancellationToken cancellationToken = default);

		/// <summary>Reads from the database, never the cache, and tracks the result: use before changing an appointment.</summary>
		Task<Appointment?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

		Task<List<Appointment>?> GetAllAppointmentsAsync(CancellationToken cancellationToken = default);

		/// <summary>One doctor's appointments, read from the database and never the cache. Not tracked.</summary>
		Task<List<Appointment>> GetByDoctorFromDatabaseAsync(Guid doctorId, CancellationToken cancellationToken = default);

		Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

		Task<bool> UpdateEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default);
	}
}
