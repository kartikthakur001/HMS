using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;
using PatientClient.DTOs;

namespace PatientClient
{
    public interface IPatientServiceClient
    {
        public Task<PatientDto> GetPatientDataByIdAsync(Guid id,CancellationToken cancellationToken);
    }
}