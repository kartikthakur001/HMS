using System.Text.Json.Serialization;
using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Commands
{
	public class AddMedicalRecordCommand : IRequest<MedicalRecord>
	{
		public string PatientID { get; set; } = string.Empty;
		public string Diagnosis { get; set; } = string.Empty;
		public string Treatment { get; set; } = string.Empty;
		[JsonRequired]
		public DateOnly DateOfVisit { get; set; }
		public string TestResults { get; set; } = string.Empty;
	}
}
