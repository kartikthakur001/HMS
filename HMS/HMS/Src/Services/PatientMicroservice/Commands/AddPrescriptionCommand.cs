using MediatR;
using PatientMicroservice.Entities;
using System.Text.Json.Serialization;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommand : IRequest<Prescription>
	{
		public string PatientID  { get; set; }
		public string DoctorId { get; set; }
		public IList<string> MedicineDetails { get; set; }
		public DateTime DateIssued { get; set; }
		public string DosageInstructions { get; set; }
	}
}
