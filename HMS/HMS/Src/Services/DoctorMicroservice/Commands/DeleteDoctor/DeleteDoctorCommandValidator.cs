using FluentValidation;

namespace DoctorMicroservice.Commands
{
    public class DeleteDoctorCommandValidator : AbstractValidator<DeleteDoctorCommand>
    {
        public DeleteDoctorCommandValidator()
        {
            RuleFor(x => x.DoctorId).NotEmpty();
        }
    }
}