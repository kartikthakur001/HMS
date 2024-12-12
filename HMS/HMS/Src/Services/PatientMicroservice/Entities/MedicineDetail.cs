using System.Text.Json.Serialization;
using Microsoft.OpenApi.Extensions;

namespace PatientMicroservice.Entities
{
        public class MedicineDetail
        {
                public string medicine { get; set; }

                [JsonConverter(typeof(JsonStringEnumConverter))]
                public DosageInstruction DosageInstructions { get; set; }
                public MedicineDetail()
                {
                }

                public MedicineDetail(string medicine, DosageInstruction DosageInstructions)
                {
                        this.medicine = medicine;
                        this.DosageInstructions = DosageInstructions;
                }
        }
}