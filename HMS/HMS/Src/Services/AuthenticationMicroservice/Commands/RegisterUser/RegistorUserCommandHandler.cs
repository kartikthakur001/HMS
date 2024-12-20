using MediatR;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;

namespace AuthenticationMicroservice.Commands
{
	public class RegistorUserCommandHandler : IRequestHandler<RegistorUserCommand, User>
	{
		private readonly IAuth _Auth;
		public RegistorUserCommandHandler(IAuth AuthService)
		{
			_Auth = AuthService;
		}

		public Task<User> Handle(RegistorUserCommand request, CancellationToken cancellationToken)
		{
			var user = new User(request.Id, request.Name, request.Email, request.Password);
			var addedUser = _Auth.RegistorUser(user);
			return addedUser;
		}

	}
}

