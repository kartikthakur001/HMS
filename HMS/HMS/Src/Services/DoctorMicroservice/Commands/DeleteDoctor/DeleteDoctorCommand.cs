using MediatR;

namespace DoctorMicroservice.Commands
{
	public class DeleteDoctorCommand : IRequest
	{
		public Guid DoctorId { get; set; }
	}
}
