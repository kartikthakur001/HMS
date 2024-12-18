using FluentValidation;


namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandValidator : AbstractValidator<UpsertAppointmentCommand>
	{
		public UpsertAppointmentCommandValidator()
		{
			RuleFor(p => p.AppointmentDateTime).NotEmpty().GreaterThanOrEqualTo(DateTime.Now).WithMessage("AppointmentDateTime is required");
			RuleFor(p=>p.Status).IsInEnum().NotEmpty().WithMessage("Status can not be empty");
		}
	}
}
