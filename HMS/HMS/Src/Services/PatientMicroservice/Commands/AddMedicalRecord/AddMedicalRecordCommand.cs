using MediatR;
using PatientMicroservice.Entities;
using System.Text.Json.Serialization;

namespace PatientMicroservice.Commands
{
	public class AddMedicalRecordCommand : IRequest<MedicalRecord?>
	{
		public string PatientID  { get; set; }
		public string Diagnosis { get; set; }
		public string Treatment { get; set; }
		public DateOnly DateOfVisit { get; set; }
		public string TestResults { get; set; }
	}
}
