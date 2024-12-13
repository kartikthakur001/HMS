using FluentValidation;
using PatientMicroservice.Commands;

namespace PatientMicroservice.Validators
{
	public class PatientValidator : AbstractValidator<UpsertPatientCommand>
	{
		public PatientValidator()
		{
			RuleFor(p => p.Name).NotEmpty().MaximumLength(20).WithMessage("Name is required and Length should be less than 20.");
			RuleFor(p => p.Address).NotEmpty().MaximumLength(50).WithMessage("Description is required and Length should be less than 50.");
			RuleFor(x => x.ContactNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$").WithMessage("Invalid phone number format.");
			RuleFor(x => x.EmergencyContact)
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$").WithMessage("Invalid phone number format.");
		}
	}
}
