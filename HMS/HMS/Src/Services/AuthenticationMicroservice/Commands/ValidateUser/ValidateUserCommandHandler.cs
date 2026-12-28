using MediatR;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;

namespace AuthenticationMicroservice.Commands
{
    // Handler for the ValidateUserCommand
    public class ValidateUserCommandHandler : IRequestHandler<ValidateUserCommand, string>
    {
        // Instance of the authentication service
        private readonly IAuth _Auth;

        // Constructor to initialize the handler with the authentication service
        public ValidateUserCommandHandler(IAuth AuthService)
        {
            _Auth = AuthService;
        }

        // Method to handle the ValidateUserCommand
        public Task<string> Handle(ValidateUserCommand request, CancellationToken cancellationToken)
        {
            // Create a new LoginRequest entity from the command request
            var loginRequest = new LoginRequest(request.Email, request.Password);

            // Validate the user using the authentication service
            var token = _Auth.Login(loginRequest, cancellationToken);

            // Return the validation token
            return token;
        }
    }
}
