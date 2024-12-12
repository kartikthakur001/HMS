namespace PatientClient.DTOs
{
		public class MedicalRecord
		{
			public string Diagnosis { get; set; } = string.Empty;
			public string Treatment { get; set; }= string.Empty;
			public DateTime DateOfVisit { get; set; }
			public string TestResults { get; set; }= string.Empty;
	    }
}
