using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;
using DoctorClient.DTOs;
using Common.APIService;

namespace DoctorClient
{
    public class DoctorServiceClient : IDoctorServiceClient

    {
        private readonly IApiService _apiservice;

        public DoctorServiceClient(IApiService apiservice)
        {
            _apiservice = apiservice;
        }

        public async Task<DoctorDto?> GetDoctorByIdAsync(Guid id,CancellationToken cancellationToken)
        {
             var url = $"Doctors/{id}/GetDoctorByIdAsync";
             
            return await _apiservice.GetAsync<DoctorDto>("Microservices", url, cancellationToken);
        }
    }
}