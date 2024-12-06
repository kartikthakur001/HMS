namespace PatientClient.DTOs
{
	public class Prescription
	{
		public string DoctorId { get; set; }
		public IList<MedicineDetail> MedicineDetails { get; set; }
		public DateTime DateIssued { get; set; }
		public string DosageInstructions { get; set; }

		// public Prescription(string DoctorId,IList<string> MedicineDetails,DateTime DateIssued,string DosageInstructions)
		// {
		// 	this.DoctorId = DoctorId;
		// 	this.MedicineDetails = MedicineDetails;
		// 	this.DateIssued = DateIssued;
		// 	this.DosageInstructions = DosageInstructions;
		// }

		// public void Update(string DoctorId,IList<string> MedicineDetails,DateTime DateIssued,string DosageInstructions)
		// {
		// 	this.DoctorId = DoctorId;
		// 	this.MedicineDetails = MedicineDetails;
		// 	this.DateIssued = DateIssued;
		// 	this.DosageInstructions = DosageInstructions;
		// }
	}
		
}
