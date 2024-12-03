using AppointmentMicroservice.Entities;

namespace AppointmentMicroservice.Interfaces
{
	public interface IAppointmentRepository
	{
		Task<Appointment?> GetByAppointmentIdAsync(Guid id);

		Task<List<Appointment>> GetAllAppointmentsAsync();

		Task DeleteAsync(Guid id);

		Task<bool> UpdateEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default);
	}
}
