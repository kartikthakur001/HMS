using PatientMicroservice.Entities;

namespace PatientMicroservice.Repository
{
	public interface IPatientRepository
	{

		Task<Patient?> GetByPatientIdAsync(Guid id, CancellationToken cancellationToken = default);

		Task<List<Patient>?> GetAllAsync(CancellationToken cancellationToken = default);

		Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

		Task<bool> UpdateEntitiesAsync(Patient patient, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Patient patient, CancellationToken cancellationToken = default);
	}
}
