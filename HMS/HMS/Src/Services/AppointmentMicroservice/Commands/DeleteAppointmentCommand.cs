using MediatR;

namespace AppointmentMicroservice.Commands
{
	public class DeleteAppointmentCommand : IRequest
	{
		public Guid AppointmentId { get; set; }
	}
}
