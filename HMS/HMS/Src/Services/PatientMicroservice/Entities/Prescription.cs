namespace PatientMicroservice.Entities
{
	public class Prescription
	{
		public int PrescriptionId { get; set; }
		public Guid PatientId { get; set; }
		public int DoctorId { get; set; }
		public string MedicineDetails { get; set; }
		public DateTime DateIssued { get; set; }
		public string DosageInstructions { get; set; }
	}
}
