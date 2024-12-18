using MediatR;
using PatientMicroservice.Entities;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommand : IRequest<Prescription>
	{
		public required string PatientID { get; set; }
		public required string DoctorId { get; set; }
		public IList<MedicineDetail>? MedicineDetails { get; set; } 
		public DateOnly DateIssued { get; set; }
	}
}
