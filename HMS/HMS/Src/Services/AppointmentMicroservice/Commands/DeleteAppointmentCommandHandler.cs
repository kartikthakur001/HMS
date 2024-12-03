using MediatR;
using AppointmentMicroservice.Interfaces;

namespace AppointmentMicroservice.Commands
{
	public class DeleteAppointmentCommandHandler:IRequestHandler<DeleteAppointmentCommand>
	{
		private readonly IAppointmentRepository _repository;

		public DeleteAppointmentCommandHandler(IAppointmentRepository repository)
		{
			_repository = repository;
		}

		public async Task Handle(DeleteAppointmentCommand request, CancellationToken cancellationToken)
		{
			var ans = await _repository.GetByAppointmentIdAsync(request.AppointmentId);
			if(ans is null)
			{
				throw new Exception("Not Found");
			}

			 await _repository.DeleteAsync(request.AppointmentId);
		}
	}
}
