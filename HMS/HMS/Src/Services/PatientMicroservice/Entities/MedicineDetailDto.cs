using System.Text.Json.Serialization;
using Microsoft.OpenApi.Extensions;

namespace PatientMicroservice.Entities
{
        public class MedicineDetailDto
        {
                public string medicine { get; set; }
                public string DosageInstructions { get; set; }
        }
}