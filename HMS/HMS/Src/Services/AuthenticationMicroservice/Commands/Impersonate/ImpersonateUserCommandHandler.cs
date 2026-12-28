using AuthenticationMicroservice.Repository;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	public class ImpersonateUserCommandHandler : IRequestHandler<ImpersonateUserCommand, string>
	{
		private readonly IAuth _auth;

		public ImpersonateUserCommandHandler(IAuth auth)
		{
			_auth = auth;
		}

		public Task<string> Handle(ImpersonateUserCommand request, CancellationToken cancellationToken)
		{
			return _auth.Impersonate(request.AdminUserId, request.TargetUserId, cancellationToken);
		}
	}
}
