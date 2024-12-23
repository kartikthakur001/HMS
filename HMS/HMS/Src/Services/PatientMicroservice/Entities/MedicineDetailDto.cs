using System.Text.Json.Serialization;
using Microsoft.OpenApi.Extensions;

namespace PatientMicroservice.Entities
{
        public class MedicineDetailDto
        {
                public string Medicine { get; init; } = string.Empty;
                public string DosageInstructions { get; init; } = string.Empty;
        }
}