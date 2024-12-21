using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommand : IRequest<PrescriptionDto>
	{
		public required string PatientID { get; set; }
		public required string DoctorId { get; set; }
		public IList<MedicineDetail> MedicineDetails { get; set; } = [];
		public DateOnly DateIssued { get; set; }
	}
}
