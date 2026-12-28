using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Repository
{
	public interface IDoctorRepository
	{
		Task<Doctor?> GetByDoctorIdAsync(Guid id);

		Task<List<Doctor>?> GetAllAsync();

		Task DeleteAsync(Guid id);

		Task<bool> SetHospitalLocationAsync(DoctorMicroservice.Commands.SetHospitalLocationCommand location, CancellationToken cancellationToken = default);
		Task<bool> UpdateEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default);

		Task<bool> AddEntitiesAsync(Doctor doctor, CancellationToken cancellationToken = default);
	}
}
