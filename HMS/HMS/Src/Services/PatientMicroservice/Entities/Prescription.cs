namespace PatientMicroservice.Entities
{
	public class Prescription
	{
		public string DoctorId { get; set; }
		public IList<MedicineDetail> MedicineDetails { get; set; }
		public DateTime DateIssued { get; set; }

        public Prescription()
		{	
		}
		public Prescription(string DoctorId,IList<MedicineDetail> MedicineDetails,DateTime DateIssued)
		{
			this.DoctorId = DoctorId;
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
		}

		public void Update(string DoctorId,IList<MedicineDetail> MedicineDetails,DateTime DateIssued)
		{
			this.DoctorId = DoctorId;
			this.MedicineDetails = MedicineDetails;
			this.DateIssued = DateIssued;
		}
	}
		
}
