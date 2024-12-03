using DoctorClient.ApiServiceSetting;
using DoctorClient.DTOs;
using DoctorClient.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DoctorClient
{
    public record DoctorServiceClient : IDoctorServiceClient
    {
        private readonly IApiService _apiservice;

        public DoctorServiceClient(IApiService apiservice)
        {
            _apiservice = apiservice;
        }

        public async Task<ActionResult<DoctorDto?>> GetDoctorByIdAsync(string id, CancellationToken cancellationToken)
        {
            var url = $"HMS/Doctors/{id}/GetDoctorByIdAsync";
            return  await _apiservice.GetAsync<DoctorDto>(ApiServiceTypes.DoctorMicroservice, url, cancellationToken);
        }
    }
}