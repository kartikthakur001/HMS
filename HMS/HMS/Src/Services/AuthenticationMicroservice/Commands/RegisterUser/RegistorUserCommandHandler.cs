using MediatR;
using AuthenticationMicroservice.Repository;

namespace AuthenticationMicroservice.Commands
{
    // Handler for the RegistorUserCommand
    public class RegistorUserCommandHandler : IRequestHandler<RegistorUserCommand, Guid>
    {
        // Instance of the authentication service
        private readonly IAuth _Auth;

        // Constructor to initialize the handler with the authentication service
        public RegistorUserCommandHandler(IAuth AuthService)
        {
            _Auth = AuthService;
        }

        // Method to handle the RegistorUserCommand
        public Task<Guid> Handle(RegistorUserCommand request, CancellationToken cancellationToken)
        {
            // The service hashes the password and always creates a Patient account
            return _Auth.RegistorUser(request.Name, request.Email, request.Password, cancellationToken);
        }
    }
}
