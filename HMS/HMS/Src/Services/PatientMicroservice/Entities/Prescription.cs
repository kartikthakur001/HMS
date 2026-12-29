namespace PatientMicroservice.Entities
{
	public class Prescription
	{
		public Guid DoctorId { get; private set; }
		public  IList<MedicineDetail>? MedicineDetails { get;  set; }
		public DateOnly DateIssued { get;  private set; }

		private Prescription()
		{
		}
		public Prescription(Guid DoctorId,IList<MedicineDetail>? MedicineDetails,DateOnly DateIssued)
		{
			this.DoctorId = DoctorId;
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
		}

		public void Update(Guid DoctorId,IList<MedicineDetail>? MedicineDetails,DateOnly DateIssued)
		{
			this.DoctorId = DoctorId;
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
		}
	}
		
}
