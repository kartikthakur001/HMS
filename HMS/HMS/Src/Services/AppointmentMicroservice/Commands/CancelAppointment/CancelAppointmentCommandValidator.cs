using FluentValidation;

namespace AppointmentMicroservice.Commands
{
	public sealed class CancelAppointmentCommandValidator : AbstractValidator<CancelAppointmentCommand>
	{
		public const int MaxNoteLength = 200;

		public CancelAppointmentCommandValidator()
		{
			RuleFor(c => c.AppointmentId).NotEmpty();
			RuleFor(c => c.CancelledBy).IsInEnum();
			RuleFor(c => c.Note).MaximumLength(MaxNoteLength);
		}
	}

	public sealed class CancelAppointmentRequestValidator : AbstractValidator<CancelAppointmentRequest>
	{
		public CancelAppointmentRequestValidator()
		{
			RuleFor(r => r.Note).MaximumLength(CancelAppointmentCommandValidator.MaxNoteLength);
		}
	}
}
