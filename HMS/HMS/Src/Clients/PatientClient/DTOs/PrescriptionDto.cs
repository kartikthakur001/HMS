namespace PatientClient.DTOs
{
	public class PrescriptionDto
	{
		public string DoctorId { get; set; } = string.Empty;
		public IList<MedicineDetailDto>? MedicineDetails { get; set; }
		public DateOnly DateIssued { get; set; }
	}
}
