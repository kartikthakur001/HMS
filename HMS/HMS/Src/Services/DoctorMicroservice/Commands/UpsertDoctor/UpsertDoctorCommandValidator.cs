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
		}
	}
}
