namespace PatientMicroservice.Entities
{
		public class MedicalRecord
		{
			
			public string Diagnosis { get; set; }
			public string Treatment { get; set; }
			public DateOnly DateOfVisit { get; set; }
			public string TestResults { get; set; }

			public MedicalRecord(string Diagnosis,string Treatment,DateOnly DateOfVisit,string TestResults)
			{
				this.Diagnosis = Diagnosis;
				this.Treatment = Treatment;
				this.DateOfVisit = DateOfVisit;
				this.TestResults = TestResults;
			}

			public void Update(string Diagnosis,string Treatment,DateOnly DateOfVisit,string TestResults)
			{
				this.Diagnosis = Diagnosis;
				this.Treatment = Treatment;
				this.DateOfVisit = DateOfVisit;
				this.TestResults = TestResults;
			}



	    }
}
