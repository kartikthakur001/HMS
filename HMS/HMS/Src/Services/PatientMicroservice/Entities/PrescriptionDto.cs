namespace PatientMicroservice.Entities
{
	public class PrescriptionDto
	{
		public string? DoctorId { get; init; }
		public IList<MedicineDetailDto>? MedicineDetails { get; init; }
		public DateOnly DateIssued { get; init; }

	}
}