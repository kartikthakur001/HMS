using MediatR;
using PatientMicroservice.Entities;
using System.Text.Json.Serialization;

namespace PatientMicroservice.Commands
{
	public class AddMedicalRecordCommand : IRequest<MedicalRecord?>
	{
		public string PatientID { get; set; } = string.Empty;
		public  string Diagnosis { get; set; } = string.Empty;
		public string Treatment { get; set; } = string.Empty;
		public DateOnly DateOfVisit { get; set; }
		public string TestResults { get; set; } = string.Empty;
	}
}
