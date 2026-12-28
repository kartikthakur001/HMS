using MediatR;
using PatientMicroservice.Repository;

namespace PatientMicroservice.Commands
{
	public class DeletePatientCommandHandler : IRequestHandler<DeletePatientCommand>
	{
		private readonly IPatientRepository _repository;

		public DeletePatientCommandHandler(IPatientRepository repository)
		{
			_repository = repository;
		}

		public async Task Handle(DeletePatientCommand request, CancellationToken cancellationToken)
		{
			var ans = await _repository.GetByPatientIdAsync(request.PatientId, cancellationToken);

			if (ans is null)
			{
				throw new ArgumentNullException(nameof(request), $"Patient:{request.PatientId} could not be found");
			}

			await _repository.DeleteAsync(request.PatientId, cancellationToken);
		}
	}
}
