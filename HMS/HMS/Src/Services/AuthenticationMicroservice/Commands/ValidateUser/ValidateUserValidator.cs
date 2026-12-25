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

            // Passwords are hashed now, so the old 25-character cap is gone; 128 bounds the hashing cost.
            RuleFor(v => v.Password)
                .NotEmpty()
                .MaximumLength(128);
        }
    }
}