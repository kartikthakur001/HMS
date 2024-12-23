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
        public Task<PatientDto?> GetPatientDataByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var url = $"{id}/GetPatientDataByIdAsync";
            return _apiservice.GetAsync<PatientDto>("PatientMicroservice", url, cancellationToken);
        }
    }
}