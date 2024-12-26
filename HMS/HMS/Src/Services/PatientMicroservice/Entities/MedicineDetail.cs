using Common.Enums;

namespace PatientMicroservice.Entities
{
        public class MedicineDetail
        {
                public string Medicine { get; private set; } =string.Empty;
                public DosageInstruction DosageInstructions { get; private set; }
                private MedicineDetail()
                {
                }
                public MedicineDetail(string Medicine, DosageInstruction DosageInstructions)
                {
                        this.Medicine = Medicine;
                        this.DosageInstructions = DosageInstructions;
                }
        }
}