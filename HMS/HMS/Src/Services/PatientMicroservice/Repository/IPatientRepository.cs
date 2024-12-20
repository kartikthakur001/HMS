using PatientMicroservice.Entities;

namespace PatientMicroservice.Repository
{
	public interface IPatientRepository
	{

		Task<Patient?> GetByPatientIdAsync(Guid id);

		Task<List<Patient>?> GetAllAsync();

		Task DeleteAsync(Guid id);

		Task<bool> UpdateEntitiesAsync(Patient patient, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Patient patient, CancellationToken cancellationToken = default);
	}
}
