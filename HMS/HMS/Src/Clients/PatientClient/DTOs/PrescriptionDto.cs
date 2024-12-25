namespace PatientClient.DTOs
{
	public class PrescriptionDto
	{
		public Guid DoctorId { get; set; } 
		public IList<MedicineDetailDto>? MedicineDetails { get; set; }
		public DateOnly DateIssued { get; set; }
	}
}
