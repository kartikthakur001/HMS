using MediatR;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Interfaces;
using Microsoft.AspNetCore.Mvc;
using AuthenticationMicroservice.Commands;

namespace AuthenticationMicroservice.Controllers
{
    [ApiController]
	[Route("[controller]")]
	public class AuthController : ControllerBase
	{
		private readonly IAuth _auth;

		private readonly IMediator _mediator;

        public AuthController(IAuth auth,IMediator mediator)
        {
			_auth = auth;
			_mediator = mediator;
		}

			[HttpPost("ValidateUser")]
			public Task<string> ValidateUser([FromBody] ValidateUserCommand cmd)
			{
				var token = _mediator.Send(cmd);
				return token;
			}

			[HttpPost("addUser")]
			public Task<User> AddUser([FromBody] AddUserCommand user)
			{
				var addeduser = _mediator.Send(user);
				return addeduser;
			}
	}
}
