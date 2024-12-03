using FluentValidation;
using AppointmentMicroservice.Commands;

namespace AppointmentMicroservice.Validators
{
	public class AppointmentValidator : AbstractValidator<UpsertAppointmentCommand>
	{
		public AppointmentValidator()
		{
			RuleFor(p => p.AppointmentDateTime).NotEmpty().GreaterThanOrEqualTo(DateTime.Now).WithMessage("AppointmentDateTime is required");
			RuleFor(p=>p.Status).IsInEnum().NotEmpty().WithMessage("Status can not be empty");
		}
	}
}
