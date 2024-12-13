using Common.APIService;
using PatientClient.DTOs;

namespace PatientClient
{
    public class PatientServiceClient : IPatientServiceClient

    {
        private readonly IApiService _apiservice;

        public PatientServiceClient(IApiService apiservice)
        {
            _apiservice = apiservice;
        }
        public Task<PatientDto?> GetPatientDataByIdAsync(Guid id,CancellationToken cancellationToken)
        {
             var url = $"{id}/GetPatientDataByIdAsync";
             
            return _apiservice.GetAsync<PatientDto>("PatientMicroservice", url, cancellationToken);
        }
    }
}