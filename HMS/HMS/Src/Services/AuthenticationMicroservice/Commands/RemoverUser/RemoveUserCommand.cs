using MediatR;

namespace AuthenticationMicroservice.Commands.RemoverUser
{
    public class RemoveUserCommand : IRequest
    {
        public Guid UserId { get; set; }
    }
}