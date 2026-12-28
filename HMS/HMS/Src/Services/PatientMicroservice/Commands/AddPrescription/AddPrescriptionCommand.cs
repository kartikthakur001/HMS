using System.Text.Json.Serialization;
using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommand : IRequest<PrescriptionDto>
	{
		public required Guid PatientID { get; set; }
		public required Guid DoctorId { get; set; }
		public IList<MedicineDetail> MedicineDetails { get; set; } = [];
		[JsonRequired]
		public DateOnly DateIssued { get; set; }
	}
}
