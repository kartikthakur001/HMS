using System.Text.Json.Serialization;
using Microsoft.OpenApi.Extensions;

namespace PatientMicroservice.Entities
{
        public class MedicineDetailDto
        {
                public string medicine { get; set; } = string.Empty;
                public string DosageInstructions { get; set; } = string.Empty;
        }
}