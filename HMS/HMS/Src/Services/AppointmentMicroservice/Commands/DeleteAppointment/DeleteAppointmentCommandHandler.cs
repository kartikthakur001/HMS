using MediatR;
using AppointmentMicroservice.Repository;

namespace AppointmentMicroservice.Commands
{
	public class DeleteAppointmentCommandHandler : IRequestHandler<DeleteAppointmentCommand>
	{
		private readonly IAppointmentRepository _repository;

		public DeleteAppointmentCommandHandler(IAppointmentRepository repository)
		{
			_repository = repository;
		}

		public async Task Handle(DeleteAppointmentCommand request, CancellationToken cancellationToken)
		{

			var ans = await _repository.GetByAppointmentIdAsync(request.AppointmentId, cancellationToken);

			if (ans is null)
			{
				throw new ArgumentNullException(nameof(request), $"Appointment:{request.AppointmentId} could not be found");
			}
			//Handles the deletion of an appointment.
			await _repository.DeleteAsync(request.AppointmentId, cancellationToken);
		}
	}
}
