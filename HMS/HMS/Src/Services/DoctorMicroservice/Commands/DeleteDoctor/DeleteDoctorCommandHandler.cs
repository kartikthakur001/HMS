using MediatR;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.Commands
{
	public class DeleteDoctorCommandHandler : IRequestHandler<DeleteDoctorCommand>
	{
		private readonly IDoctorRepository DoctorRepository;

		public DeleteDoctorCommandHandler(IDoctorRepository repository)
		{
			DoctorRepository = repository;
		}

		public async Task Handle(DeleteDoctorCommand request, CancellationToken cancellationToken)
		{
			var ans = await DoctorRepository.GetByDoctorIdAsync(request.DoctorId, cancellationToken);

			if (ans is null)
			{
				throw new ArgumentNullException(nameof(request), $"Doctor:{request.DoctorId} could not be found");
			}

			await DoctorRepository.DeleteAsync(request.DoctorId, cancellationToken);
		}
	}
}
