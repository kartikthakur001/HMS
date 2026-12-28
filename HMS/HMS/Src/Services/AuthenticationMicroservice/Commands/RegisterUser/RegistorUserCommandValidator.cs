using FluentValidation;

namespace AuthenticationMicroservice.Commands
{
    public class RegistorUserCommandValidator : AbstractValidator<RegistorUserCommand>
    {
        public RegistorUserCommandValidator()
        {
            RuleFor(v => v.Email)
                   .NotEmpty().WithMessage("Email can not be empty")
                   .MinimumLength(5).WithMessage("Email Length should be greater than 5 letters")
                   .MaximumLength(100).WithMessage("Email should be at most 100 characters")
                   .EmailAddress().WithMessage("Email should have a proper format");

            RuleFor(v => v.Name)
                .NotEmpty().WithMessage("Name can not be empty")
                .MaximumLength(25).WithMessage("Name should be under 30 letters");

            RuleFor(v => v.Password)
                .NotEmpty()
                .MinimumLength(7).WithMessage("Password Length should be greater than 7 letters")
                .MaximumLength(128).WithMessage("Password should be at most 128 characters");
        }
    }
}