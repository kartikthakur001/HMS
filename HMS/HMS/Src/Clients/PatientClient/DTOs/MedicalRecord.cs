namespace PatientClient.DTOs
{
		public class MedicalRecord
		{
			public string Diagnosis { get; set; }
			public string Treatment { get; set; }
			public DateTime DateOfVisit { get; set; }
			public string TestResults { get; set; }

			// public MedicalRecord(string Diagnosis,string Treatment,DateTime DateOfVisit,string TestResults)
			// {
			// 	this.Diagnosis = Diagnosis;
			// 	this.Treatment = Treatment;
			// 	this.DateOfVisit = DateOfVisit;
			// 	this.TestResults = TestResults;
			// }

			// public void Update(string Diagnosis,string Treatment,DateTime DateOfVisit,string TestResults)
			// {
			// 	this.Diagnosis = Diagnosis;
			// 	this.Treatment = Treatment;
			// 	this.DateOfVisit = DateOfVisit;
			// 	this.TestResults = TestResults;
			// }
	    }
}
