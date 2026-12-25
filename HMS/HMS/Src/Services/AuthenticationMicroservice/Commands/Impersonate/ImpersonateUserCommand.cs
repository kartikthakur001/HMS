using MediatR;

namespace AuthenticationMicroservice.Commands
{
	// Returns a short-lived token that acts as TargetUserId. Both ids come from the route and the caller's token.
	public record ImpersonateUserCommand(Guid AdminUserId, Guid TargetUserId) : IRequest<string>;
}
