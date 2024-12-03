using MediatR;

namespace PatientMicroservice.Commands
{
	public class DeletePatientCommand : IRequest
	{
		public Guid PatientId { get; set; }
	}
}
