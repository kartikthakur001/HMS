using MediatR;

namespace AuthenticationMicroservice.Commands
{
    // Command to validate a user
    public class ValidateUserCommand : IRequest<string>
    {
        // Email of the user
        public string Email { get; set; } = string.Empty;

        // Password of the user
        public string Password { get; set; } = string.Empty;
    }
}
