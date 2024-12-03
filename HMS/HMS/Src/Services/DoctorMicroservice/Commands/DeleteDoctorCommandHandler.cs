using MediatR;
using DoctorMicroservice.Interfaces;

namespace DoctorMicroservice.Commands
{
	public class DeleteDoctorCommandHandler:IRequestHandler<DeleteDoctorCommand>
	{
		private readonly IDoctorRepository _repository;

		public DeleteDoctorCommandHandler(IDoctorRepository repository)
		{
			_repository = repository;
		}

		public async Task Handle(DeleteDoctorCommand request, CancellationToken cancellationToken)
		{
			var ans = await _repository.GetByDoctorIdAsync(request.DoctorId);
			if(ans is null)
			{
				throw new Exception("Not Found");
			}

			 await _repository.DeleteAsync(request.DoctorId);
		}
	}
}
