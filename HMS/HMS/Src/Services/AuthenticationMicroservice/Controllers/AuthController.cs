using MediatR;
using AuthenticationMicroservice.Entities;
using Microsoft.AspNetCore.Mvc;
using AuthenticationMicroservice.Commands;

namespace AuthenticationMicroservice.Controllers
{
	[ApiController]
	[Route("[controller]")]
	public class AuthController : ControllerBase
	{
		// Instance of IMediator for sending commands and queries
		private readonly IMediator _mediator;

		// Constructor to initialize the controller with IMediator
		public AuthController(IMediator mediator)
		{
			_mediator = mediator;
		}

		// Endpoint to validate a user asynchronously
		[HttpPost("ValidateUserAsync")]
		public async Task<string> ValidateUserAsync([FromBody] ValidateUserCommand command)
		{
			// Send the ValidateUserCommand to the mediator and return the token
			var token = await _mediator.Send(command);
			return token;
		}

		// Endpoint to register a new user asynchronously
		[HttpPost("RegistorUserAsync")]
		public async Task<Guid> RegistorUserAsync([FromBody] RegistorUserCommand user)
		{
			// Send the RegistorUserCommand to the mediator and return the added userId
			var addeduserId = await _mediator.Send(user);
			return addeduserId;
		}

		// Endpoint to remove a user asynchronously
		[HttpDelete("{id}/RemoveUserAsync")]
		public async Task<IActionResult> RemoveUserAsync(Guid id)
		{
			// Send the RemoveUserCommand to the mediator
			await _mediator.Send(new RemoveUserCommand { UserId = id });
			// Return an OK response with a message
			return Ok("Deleted");
		}
	}
}
