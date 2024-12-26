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
            TimeSpan pollingInterval = TimeSpan.FromSeconds(5);
            TimeSpan timeout = TimeSpan.FromMinutes(10);
            var DoctorDto =  await _apiservice.LongPollAsync<DoctorDto>("DoctorMicroservice", url, pollingInterval, timeout, cancellationToken);
            return DoctorDto;
        }
    }
}