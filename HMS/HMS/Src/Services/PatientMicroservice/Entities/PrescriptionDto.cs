namespace PatientMicroservice.Entities
{
	public class PrescriptionDto
	{
		public Guid DoctorId { get; init; } = Guid.Empty;
		public IList<MedicineDetailDto>? MedicineDetails { get; init; }
		public DateOnly DateIssued { get; init; }

	}
}