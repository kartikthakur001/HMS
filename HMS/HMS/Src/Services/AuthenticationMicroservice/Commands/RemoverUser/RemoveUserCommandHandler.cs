using AuthenticationMicroservice.Repository;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
    // Handler for the RemoveUserCommand
    public class RemoveUserCommandHandler : IRequestHandler<RemoveUserCommand>
    {
        // Instance of the authentication service
        private readonly IAuth _Auth;

        // Constructor to initialize the handler with the authentication service
        public RemoveUserCommandHandler(IAuth AuthService)
        {
            _Auth = AuthService;
        }

        // Method to handle the RemoveUserCommand
        public async Task Handle(RemoveUserCommand request, CancellationToken cancellationToken)
        {
            // Retrieve the user by ID
            var ans = await _Auth.GetUserById(request.UserId, cancellationToken);

            // If the user is not found, throw an exception
            if (ans is null)
            {
                throw new ArgumentNullException(nameof(request), $"User:{request.UserId} could not be found");
            }

            // Remove the user using the authentication service
            await _Auth.RemoveUser(request.UserId, cancellationToken);
        }
    }
}