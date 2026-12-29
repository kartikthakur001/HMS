using PatientMicroservice.Entities;

namespace PatientMicroservice.Repository
{
	public interface IPatientRepository
	{

		/// <summary>May return a cached copy up to an hour old. For display only; it can't be saved.</summary>
		Task<Patient?> GetByPatientIdAsync(Guid id, CancellationToken cancellationToken = default);

		Task<List<Patient>?> GetAllAsync(CancellationToken cancellationToken = default);

		Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

		/// <summary>Reads from the database, never the cache, and tracks the result: use with <see cref="SaveChangesAsync"/>.</summary>
		Task<Patient?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

		/// <summary>
		/// Saves a patient from <see cref="FindForUpdateAsync"/>. Throws DbUpdateConcurrencyException, and saves nothing,
		/// if the document changed since it was read.
		/// </summary>
		Task SaveChangesAsync(Patient patient, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Patient patient, CancellationToken cancellationToken = default);
	}
}
