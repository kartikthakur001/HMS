using MediatR;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Interfaces;
using FluentValidation;


namespace AuthenticationMicroservice.Commands
{
    public class AddUserCommandHandler : IRequestHandler<AddUserCommand,User>
    {
		private readonly IAuth _Auth;
		public AddUserCommandHandler(IAuth AuthService)
		{
			_Auth = AuthService;
		}

		public Task<User> Handle(AddUserCommand request,CancellationToken cancellationToken)
		{
			var user  = new User(request.Id,request.Name,request.Email,request.Password);
			var addedUser = _Auth.AddUser(user);
			return addedUser;	
		}

    }
}

