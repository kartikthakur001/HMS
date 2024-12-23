using MediatR;

namespace AuthenticationMicroservice.Commands
{
    public class RemoveUserCommand : IRequest
    {
        public Guid UserId { get; set; }
    }
}