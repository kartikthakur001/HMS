using MediatR;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Interfaces;


namespace AuthenticationMicroservice.Commands
{
    public class ValidateUserCommandHandler : IRequestHandler<ValidateUserCommand,string>
    {
		private readonly IAuth _Auth;
		
		public ValidateUserCommandHandler(IAuth AuthService)
		{
			_Auth = AuthService;
		}

		public Task<string> Handle(ValidateUserCommand request,CancellationToken cancellationToken)
		{
			var loginRequest  = new LoginRequest(request.Email,request.password);
			var token =  _Auth.Login(loginRequest);
			return token;	
		}

    }
}

