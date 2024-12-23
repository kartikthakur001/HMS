using DoctorClient.DTOs;
using Common.ClientService;

namespace DoctorClient
{
    public class DoctorServiceClient : IDoctorServiceClient
    {
        private readonly IClientService _apiservice;

        public DoctorServiceClient(IClientService apiservice)
        {
            _apiservice = apiservice;
        }

        public async Task<DoctorDto?> GetDoctorByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var url = $"{id}/GetDoctorByIdAsync";
            return await _apiservice.GetAsync<DoctorDto>("DoctorMicroservice", url, cancellationToken);
        }
    }
}