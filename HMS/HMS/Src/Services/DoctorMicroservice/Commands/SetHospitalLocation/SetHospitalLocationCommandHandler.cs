using DoctorMicroservice.Repository;
using MediatR;

namespace DoctorMicroservice.Commands
{
	public class SetHospitalLocationCommandHandler : IRequestHandler<SetHospitalLocationCommand, bool>
	{
		private readonly IDoctorRepository _doctorRepository;

		public SetHospitalLocationCommandHandler(IDoctorRepository doctorRepository)
		{
			_doctorRepository = doctorRepository;
		}

		/// <returns>False when there is no such doctor.</returns>
		public Task<bool> Handle(SetHospitalLocationCommand request, CancellationToken cancellationToken) =>
			_doctorRepository.SetHospitalLocationAsync(request, cancellationToken);
	}
}
