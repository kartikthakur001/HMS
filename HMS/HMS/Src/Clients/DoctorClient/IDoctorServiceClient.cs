using DoctorClient.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace DoctorClient
{
    public interface IDoctorServiceClient
    {
     Task<ActionResult<DoctorDto?>> GetDoctorByIdAsync(string id, CancellationToken cancellationToken); 
    }
}