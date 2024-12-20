using DoctorClient.DTOs;

namespace DoctorClient
{
    public interface IDoctorServiceClient
    {
        public Task<DoctorDto?> GetDoctorByIdAsync(Guid id, CancellationToken cancellationToken);
    }
}