using FluentValidation;

namespace DoctorMicroservice.Commands
{
    public class AddScheduleCommandValidator : AbstractValidator<AddScheduleCommand>
    {
        public AddScheduleCommandValidator()
        {
            RuleFor(s => s).NotEmpty();
            RuleFor(s => s.DoctorId).NotEmpty();
        }

    }
}