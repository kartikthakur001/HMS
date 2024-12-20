using MediatR;
using AuthenticationMicroservice.Entities;
using Microsoft.AspNetCore.Mvc;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Commands.RemoverUser;

namespace AuthenticationMicroservice.Controllers
{
	[ApiController]
	[Route("[controller]")]
	public class AuthController : ControllerBase
	{
		private readonly IMediator _mediator;

		public AuthController(IMediator mediator)
		{
			_mediator = mediator;
		}

		[HttpPost("ValidateUserAsync")]
		public async Task<string> ValidateUserAsync([FromBody] ValidateUserCommand cmd)
		{
			var token = await _mediator.Send(cmd);
			return token;
		}

		[HttpPost("RegistorUserAsync")]
		public async Task<User> RegistorUserAsync([FromBody] RegistorUserCommand user)
		{
			var addeduser = await _mediator.Send(user);
			return addeduser;
		}

		[HttpDelete("{id}/RemoveUserAsync")]
		public async Task<IActionResult> RemoveUserAsync(Guid id)
		{
			await _mediator.Send(new RemoveUserCommand{UserId = id});
			return Ok("Deleted");
		}
	}
}
