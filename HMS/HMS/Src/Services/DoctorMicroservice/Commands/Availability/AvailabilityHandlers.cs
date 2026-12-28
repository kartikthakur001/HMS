using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using MediatR;

namespace DoctorMicroservice.Commands
{
	public sealed class SetFeesCommandHandler(IDoctorRepository doctors) : IRequestHandler<SetFeesCommand, bool>
	{
		public async Task<bool> Handle(SetFeesCommand request, CancellationToken cancellationToken)
		{
			var doctor = await doctors.FindForUpdateAsync(request.DoctorId, cancellationToken);
			if (doctor is null) return false;

			doctor.SetFees(request.Fee20Minutes, request.Fee40Minutes);
			await doctors.SaveChangesAsync(doctor, cancellationToken);
			return true;
		}
	}

	public sealed class BlockTimeCommandHandler(IDoctorRepository doctors) : IRequestHandler<BlockTimeCommand, bool>
	{
		public async Task<bool> Handle(BlockTimeCommand request, CancellationToken cancellationToken)
		{
			var doctor = await doctors.FindForUpdateAsync(request.DoctorId, cancellationToken);
			if (doctor is null) return false;

			doctor.BlockedTimes.Add(new BlockedTime { Date = request.Date, StartTime = request.StartTime, EndTime = request.EndTime });
			await doctors.SaveChangesAsync(doctor, cancellationToken);
			return true;
		}
	}

	public sealed class UnblockTimeCommandHandler(IDoctorRepository doctors) : IRequestHandler<UnblockTimeCommand, bool>
	{
		public async Task<bool> Handle(UnblockTimeCommand request, CancellationToken cancellationToken)
		{
			var doctor = await doctors.FindForUpdateAsync(request.DoctorId, cancellationToken);
			if (doctor is null || doctor.BlockedTimes.RemoveAll(b => b.BlockedTimeID == request.BlockedTimeId) == 0) return false;

			await doctors.SaveChangesAsync(doctor, cancellationToken);
			return true;
		}
	}
}
