using Common.Enums;
using Common.Scheduling;
using FluentValidation;


namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommandValidator : AbstractValidator<UpsertAppointmentCommand>
	{
		public UpsertAppointmentCommandValidator()
		{
			RuleFor(p => p.PatientID).NotEmpty().WithMessage("PatientId is required");
			RuleFor(p => p.DoctorID).NotEmpty().WithMessage("DoctorId is required");
			RuleFor(p => p.ReasonforVisit).NotEmpty().WithMessage("ReasonforVisit is required");
			RuleFor(P=>P.AppointmentDateTime).NotEmpty().WithMessage("AppointmentDateTime is required");
			RuleFor(p => p.DurationMinutes)
				.Must(minutes => minutes is null || SlotPlanner.IsVisitLength(minutes.Value))
				.WithMessage("A visit is 20 or 40 minutes.");
			RuleFor(p => p.Status).NotEmpty().NotEmpty().IsEnumName(typeof(Status), false);
			// Cancelling goes through POST Appointments/{id}/CancelAsync, which records who cancelled and notifies the other party.
			RuleFor(p => p.Status)
				.Must(status => !string.Equals(status, nameof(Common.Enums.Status.Cancelled), StringComparison.OrdinalIgnoreCase))
				.WithMessage("Use the cancel endpoint to cancel an appointment.");
		}
	}
}
