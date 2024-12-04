namespace PatientMicroservice.Entities
{
	public class Prescription
	{
		public string DoctorId { get; set; }
		public string MedicineDetails { get; set; }
		public DateTime DateIssued { get; set; }
		public string DosageInstructions { get; set; }

		public Prescription(string DoctorId,string MedicineDetails,DateTime DateIssued,string DosageInstructions)
		{
			this.DoctorId = DoctorId;
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
			this.DosageInstructions = DosageInstructions;
		}
	}
		
}
