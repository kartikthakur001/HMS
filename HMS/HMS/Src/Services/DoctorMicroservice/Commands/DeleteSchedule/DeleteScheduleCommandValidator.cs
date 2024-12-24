using FluentValidation;

namespace DoctorMicroservice.Commands
{
    public class DeleteScheduleCommandValidator: AbstractValidator<DeleteScheduleCommand>
    {
        public DeleteScheduleCommandValidator()
        {
            RuleFor(x => x.DoctorId).NotEmpty();
            RuleFor(x => x.ScheduleId).NotEmpty();
        }
    }
}
