using System.Buffers;
using Common.ClientService;
using PatientClient.DTOs;

namespace PatientClient
{
    public class PatientServiceClient : IPatientServiceClient

    {
        private readonly IClientService _apiservice;

        public PatientServiceClient(IClientService apiservice)
        {
            _apiservice = apiservice;
        }
        public async Task<PatientDto?> GetPatientDataByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var url = $"{id}/GetPatientDataByIdAsync";
            TimeSpan pollingInterval = TimeSpan.FromSeconds(5);
            TimeSpan timeout = TimeSpan.FromMinutes(10);
            var patientDto =  await _apiservice.LongPollAsync<PatientDto>("PatientMicroservice", url, pollingInterval, timeout, cancellationToken);
            return patientDto;
        }
    }
}