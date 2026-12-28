using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Repository
{
	public interface IDoctorRepository
	{
		Task<Doctor?> GetByDoctorIdAsync(Guid id, CancellationToken cancellationToken = default);

		Task<List<Doctor>?> GetAllAsync(CancellationToken cancellationToken = default);

		Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

		Task<bool> SetHospitalLocationAsync(DoctorMicroservice.Commands.SetHospitalLocationCommand location, CancellationToken cancellationToken = default);
		Task<bool> UpdateEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default);
	}
}
