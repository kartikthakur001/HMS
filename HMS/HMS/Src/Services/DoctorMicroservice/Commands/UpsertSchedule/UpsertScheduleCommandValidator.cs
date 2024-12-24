using FluentValidation;
using Microsoft.Azure.Cosmos.Linq;

namespace DoctorMicroservice.Commands
{
    public class AddScheduleCommandValidator : AbstractValidator<UpsertScheduleCommand>
    {
        public AddScheduleCommandValidator()
        {
            RuleFor(s => s.DoctorId).NotEmpty();
            RuleFor(s => s.DayOfWeek).NotEmpty();
            RuleFor(s => s.StartTime).NotEmpty();
            RuleFor(s => s.EndTime).NotEmpty();
        }

    }
}