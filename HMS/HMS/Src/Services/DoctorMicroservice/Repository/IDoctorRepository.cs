using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Repository
{
	public interface IDoctorRepository
	{
		Task<Doctor?> GetByDoctorIdAsync(Guid id, CancellationToken cancellationToken = default);

		Task<List<Doctor>?> GetAllAsync(CancellationToken cancellationToken = default);

		Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

		Task<bool> SetHospitalLocationAsync(DoctorMicroservice.Commands.SetHospitalLocationCommand location, CancellationToken cancellationToken = default);
		/// <summary>Reads from the database, never the cache, and tracks the result: use with <see cref="SaveChangesAsync"/>.</summary>
		Task<Doctor?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

		/// <summary>Saves a doctor from <see cref="FindForUpdateAsync"/>. Fails if the document changed since it was read.</summary>
		Task SaveChangesAsync(Doctor doctor, CancellationToken cancellationToken = default);

		Task<bool> UpdateEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default);
	}
}
