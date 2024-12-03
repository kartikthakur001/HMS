using AuthenticationMicroservice.Commands;
using FluentValidation;

namespace AuthenticationMicroservice.Validator
{
    public class ValidateUserValidator : AbstractValidator<ValidateUserCommand>
    {
        public ValidateUserValidator()
        {
            RuleFor(v => v.Email)
                   .NotEmpty()
                   .MaximumLength(100)
                   .EmailAddress();

            RuleFor(v => v.password)
                .NotEmpty()
                .MaximumLength(25);
        }
    }
}