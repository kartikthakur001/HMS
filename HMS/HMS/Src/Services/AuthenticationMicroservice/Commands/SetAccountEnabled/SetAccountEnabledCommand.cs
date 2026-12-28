using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	// Disables (Enabled = false) or re-enables a doctor or patient login. Ids come from the route and the caller's token.
	public record SetAccountEnabledCommand(Guid ActingUserId, Guid TargetUserId, bool Enabled) : IRequest<UserSummaryDto>;

	public class SetAccountEnabledCommandHandler : IRequestHandler<SetAccountEnabledCommand, UserSummaryDto>
	{
		private readonly IAuth _auth;

		public SetAccountEnabledCommandHandler(IAuth auth)
		{
			_auth = auth;
		}

		public async Task<UserSummaryDto> Handle(SetAccountEnabledCommand request, CancellationToken cancellationToken)
		{
			var user = request.Enabled
				? await _auth.Enable(request.ActingUserId, request.TargetUserId, cancellationToken)
				: await _auth.Disable(request.ActingUserId, request.TargetUserId, cancellationToken);
			return UserSummaryDto.From(user);
		}
	}
}
