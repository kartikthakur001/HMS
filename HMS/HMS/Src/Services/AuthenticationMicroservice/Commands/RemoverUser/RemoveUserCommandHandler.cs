using AuthenticationMicroservice.Repository;
using MediatR;

namespace AuthenticationMicroservice.Commands.RemoverUser
{
    public class RemoveUserCommandHandler : IRequestHandler<RemoveUserCommand>
    {
        private readonly IAuth _Auth;
        public RemoveUserCommandHandler(IAuth AuthService)
        {
            _Auth = AuthService;
        }

        public async Task Handle(RemoveUserCommand request, CancellationToken cancellationToken)
        {
            var ans = await _Auth.GetUserById(request.UserId);

            if (ans is null)
            {
                throw new ArgumentNullException(nameof(request), $"User:{request.UserId} could not be found");
            }

            await _Auth.RemoveUser(request.UserId);
        }

    }
}