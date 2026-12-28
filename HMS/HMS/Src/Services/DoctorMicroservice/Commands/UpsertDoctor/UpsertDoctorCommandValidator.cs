using Common.Enums;
using FluentValidation;


namespace DoctorMicroservice.Commands
{
	public class UpsertDoctorCommandValidator : AbstractValidator<UpsertDoctorCommand>
	{
		public UpsertDoctorCommandValidator()
		{
			RuleFor(p => p.Name).NotEmpty().MaximumLength(20).WithMessage("Name is required and Length should be less than 20.");
			RuleFor(p => p.Specialization).NotEmpty().NotEmpty().IsEnumName(typeof(Specialization), false);
			RuleFor(p => p.LicenseNumber).NotEmpty().MaximumLength(20).WithMessage("LicenseNumber is required and Length should be less than 20.");
			RuleFor(p => p.ContactInfo).NotEmpty().Matches(@"^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$").WithMessage("Invalid phone number format.");
			RuleFor(p => p.HospitalAffiliation).NotEmpty().MaximumLength(50).WithMessage("HospitalAffiliation is required and Length should be less than 50.");
			RuleFor(p => p.HospitalLatitude).InclusiveBetween(-90, 90);
			RuleFor(p => p.HospitalLongitude).InclusiveBetween(-180, 180);
			RuleFor(p => p.HospitalLongitude).Must((command, longitude) => longitude.HasValue == command.HospitalLatitude.HasValue)
				.WithMessage("Give both latitude and longitude, or neither.");
			RuleFor(p => p.HospitalCity).MaximumLength(50);
			RuleFor(p => p.HospitalPinCode).Matches(@"^\d{6}$").When(p => !string.IsNullOrEmpty(p.HospitalPinCode))
				.WithMessage("PIN code must be 6 digits.");
		}
	}
}
