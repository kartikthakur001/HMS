using FluentValidation;


namespace DoctorMicroservice.Commands
{
	public class UpsertDoctorCommandValidator : AbstractValidator<UpsertDoctorCommand>
	{
		public UpsertDoctorCommandValidator()
		{
			RuleFor(p => p.Name).NotEmpty().MaximumLength(20).WithMessage("Name is required and Length should be less than 20.");
		}
	}
}
