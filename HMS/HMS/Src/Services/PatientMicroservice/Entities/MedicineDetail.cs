using Common.Enums;

namespace PatientMicroservice.Entities
{
        public class MedicineDetail
        {
                public string? medicine { get; set; }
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