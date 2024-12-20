using FluentValidation;

namespace AuthenticationMicroservice.Commands
{
    public class ValidateUserValidator : AbstractValidator<ValidateUserCommand>
    {
        public ValidateUserValidator()
        {
            RuleFor(v => v.Email)
                   .NotEmpty()
                   .MaximumLength(100)
                   .EmailAddress();

            RuleFor(v => v.Password)
                .NotEmpty()
                .MaximumLength(25);
        }
    }
}