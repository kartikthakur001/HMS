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
			RuleFor(p => p.ContactNumber).NotEmpty().MaximumLength(11).WithMessage("color is required and Length should be less than 10.");
		}
	}
}
