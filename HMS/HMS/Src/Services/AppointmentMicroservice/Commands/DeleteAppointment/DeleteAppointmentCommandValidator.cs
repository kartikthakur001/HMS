using FluentValidation;

namespace AppointmentMicroservice.Commands
{
    public class DeleteAppointmentCommandValidator:AbstractValidator<DeleteAppointmentCommand>
    {
        public DeleteAppointmentCommandValidator()
        {
            RuleFor(x => x).NotEmpty();
        }
    }
}