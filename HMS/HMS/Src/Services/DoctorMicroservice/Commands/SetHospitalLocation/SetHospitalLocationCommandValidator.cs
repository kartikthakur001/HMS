using FluentValidation;

namespace DoctorMicroservice.Commands
{
	public class SetHospitalLocationCommandValidator : AbstractValidator<SetHospitalLocationCommand>
	{
		public SetHospitalLocationCommandValidator()
		{
			RuleFor(p => p.Latitude).InclusiveBetween(-90, 90);
			RuleFor(p => p.Longitude).InclusiveBetween(-180, 180);
			RuleFor(p => p.Longitude).Must((command, longitude) => longitude.HasValue == command.Latitude.HasValue)
				.WithMessage("Give both latitude and longitude, or neither.");
			RuleFor(p => p.City).MaximumLength(50);
			RuleFor(p => p.PinCode).Matches(@"^\d{6}$").When(p => !string.IsNullOrEmpty(p.PinCode))
				.WithMessage("PIN code must be 6 digits.");
		}
	}
}
