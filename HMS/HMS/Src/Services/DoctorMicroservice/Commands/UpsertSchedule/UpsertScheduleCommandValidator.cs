using FluentValidation;

namespace DoctorMicroservice.Commands
{
    public class UpsertScheduleCommandValidator : AbstractValidator<UpsertScheduleCommand>
    {
        public UpsertScheduleCommandValidator()
        {
            RuleFor(s => s.DoctorId).NotEmpty();
            RuleFor(s => s.Date).NotEmpty().Must(BeInTheFuture).WithMessage("Date must be in the future");
            RuleFor(s => s.StartTime).NotEmpty();
            RuleFor(s => s.EndTime).NotEmpty();
            RuleFor(s => s.EndTime).GreaterThan(s => s.StartTime).WithMessage("End time must be later than the start time");
        }
        private static bool BeInTheFuture(DateOnly date)
        {
            return date.ToDateTime(TimeOnly.MinValue) > DateTime.Now;
        }
    }
}