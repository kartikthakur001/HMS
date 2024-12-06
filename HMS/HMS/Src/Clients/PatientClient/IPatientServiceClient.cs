using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;

namespace PatientClient
{
    public interface IPatientServiceClient
    {
        public Task<IActionResult> GetPatientDataByIdAsync(Guid id,CancellationToken cancellationToken);
    }
}