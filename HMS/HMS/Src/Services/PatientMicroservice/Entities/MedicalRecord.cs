namespace PatientMicroservice.Entities
{
		public class MedicalRecord
		{
			public int RecordId { get; set; }
			public Guid PatientId { get; set; }
			public int DoctorId { get; set; }
			public string Diagnosis { get; set; }
			public string Treatment { get; set; }
			public DateTime DateOfVisit { get; set; }
			public string TestResults { get; set; }
	    }
}
