using MediatR;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;

namespace AuthenticationMicroservice.Commands
{
    // Handler for the RegistorUserCommand
    public class RegistorUserCommandHandler : IRequestHandler<RegistorUserCommand, int>
    {
        // Instance of the authentication service
        private readonly IAuth _Auth;

        // Constructor to initialize the handler with the authentication service
        public RegistorUserCommandHandler(IAuth AuthService)
        {
            _Auth = AuthService;
        }

        // Method to handle the RegistorUserCommand
        public Task<int> Handle(RegistorUserCommand request, CancellationToken cancellationToken)
        {
            // Create a new User entity from the command request
            var user = new User(request.Name, request.Email, request.Password);

            // Register the user using the authentication service
            var addedUser = _Auth.RegistorUser(user);

            // Return the registered user
            return Task.FromResult(addedUser.Id);
        }
    }
}
