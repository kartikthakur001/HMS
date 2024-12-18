namespace PatientClient.DTOs
{
	public class Prescription
	{
		public required string DoctorId { get; set; }
		public IList<MedicineDetail>? MedicineDetails { get; set; }
		public DateOnly DateIssued { get; set; }
	}
		
}
