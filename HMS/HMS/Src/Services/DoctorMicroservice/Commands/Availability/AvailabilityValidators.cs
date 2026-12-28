using Common.Scheduling;
using FluentValidation;

namespace DoctorMicroservice.Commands
{
	public sealed class SetFeesCommandValidator : AbstractValidator<SetFeesCommand>
	{
		private const decimal HighestFee = 100_000;

		public SetFeesCommandValidator()
		{
			RuleFor(c => c.DoctorId).NotEmpty();
			RuleFor(c => c.Fee20Minutes).InclusiveBetween(0, HighestFee);
			RuleFor(c => c.Fee40Minutes).InclusiveBetween(0, HighestFee);
		}
	}

	public sealed class BlockTimeCommandValidator : AbstractValidator<BlockTimeCommand>
	{
		public BlockTimeCommandValidator(TimeProvider timeProvider)
		{
			RuleFor(c => c.DoctorId).NotEmpty();
			RuleFor(c => c.Date).Must(date => date >= ClinicClock.Today(timeProvider)).WithMessage("Date can't be in the past.");
			RuleFor(c => c.EndTime).Must((command, end) => end.HasValue == command.StartTime.HasValue)
				.WithMessage("Give both a start and an end time, or neither.");
			RuleFor(c => c.EndTime).GreaterThan(c => c.StartTime)
				.When(c => c.StartTime.HasValue && c.EndTime.HasValue)
				.WithMessage("End time must be later than the start time.");
		}
	}
}
