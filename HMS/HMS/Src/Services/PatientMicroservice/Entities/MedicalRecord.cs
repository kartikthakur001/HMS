namespace PatientMicroservice.Entities
{
	public class MedicalRecord
	{
		public string? Diagnosis { get; private set; }
		public string? Treatment { get; private set; }
		public DateOnly DateOfVisit { get; private set; }
		public string? TestResults { get; private set; } 

		private MedicalRecord()
		{
		}
		public MedicalRecord(string Diagnosis, string Treatment, DateOnly DateOfVisit, string TestResults)
		{
			this.Diagnosis = Diagnosis;
			this.Treatment = Treatment;
			this.DateOfVisit = DateOfVisit;
			this.TestResults = TestResults;
		}

		public void Update(string Diagnosis, string Treatment, DateOnly DateOfVisit, string TestResults)
		{
			this.Diagnosis = Diagnosis;
			this.Treatment = Treatment;
			this.DateOfVisit = DateOfVisit;
			this.TestResults = TestResults;
		}
	}
}
