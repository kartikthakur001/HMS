using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;
using PatientClient.DTOs;
using PatientClient.Interfaces;

namespace PatientClient
{
    public class PatientServiceClient : IPatientServiceClient

    {
        private readonly IApiService _apiservice;

        public PatientServiceClient(IApiService apiservice)
        {
            _apiservice = apiservice;
        }
        public Task<IActionResult?> GetPatientDataByIdAsync(Guid id,CancellationToken cancellationToken)
        {
             var url = $"https://localhost:7041/Patients/{id}/GetPatientDataByIdAsync";
             
            return _apiservice.GetAsync<IActionResult>("PatientMicroservice", url, cancellationToken);
        }
    }
}