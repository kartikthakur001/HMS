using FluentValidation;
using DoctorMicroservice.Commands;

namespace DoctorMicroservice.Validators
{
	public class DoctorValidator : AbstractValidator<UpsertDoctorCommand>
	{
		public DoctorValidator()
		{
			RuleFor(p => p.Name).NotEmpty().MaximumLength(20).WithMessage("Name is required and Length should be less than 20.");
		}
	}
}
