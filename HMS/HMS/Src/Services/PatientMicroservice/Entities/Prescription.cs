namespace PatientMicroservice.Entities
{
	public class Prescription
	{
		public string? DoctorId { get; private set; }
		public  IList<MedicineDetail>? MedicineDetails { get;  set; }
		public DateOnly DateIssued { get;  private set; }

		private Prescription()
		{
		}
		public Prescription(string DoctorId,IList<MedicineDetail> MedicineDetails,DateOnly DateIssued)
		{
			this.DoctorId = DoctorId;
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
		}

		public void Update(IList<MedicineDetail> MedicineDetails,DateOnly DateIssued)
		{
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
		}
	}
		
}
