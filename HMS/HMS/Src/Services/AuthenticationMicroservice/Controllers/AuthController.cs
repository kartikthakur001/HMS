using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Queries;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

		// Login: returns a JWT carrying the user's role and linked record ids.
		// A refused sign-in (unknown email, wrong password, disabled account) is a 401 with one generic message;
		// anything else that goes wrong stays a 500.
		[AllowAnonymous]
		[HttpPost("ValidateUserAsync")]
		[ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
		public async Task<ActionResult<string>> ValidateUserAsync([FromBody] ValidateUserCommand command)
		{
			try
			{
				return await _mediator.Send(command);
			}
			catch (InvalidCredentialsException)
			{
				return Unauthorized(new ProblemDetails
				{
					Status = StatusCodes.Status401Unauthorized,
					Title = InvalidCredentialsException.PublicMessage,
				});
			}
		}

		// Self-registration. Always creates a Patient account.
		[AllowAnonymous]
		[HttpPost("RegistorUserAsync")]
		public async Task<Guid> RegistorUserAsync([FromBody] RegistorUserCommand user)
		{
			return await _mediator.Send(user);
		}

		// Admin: list every login with its role and linked record.
		[Authorize(Roles = AppRoles.Admin)]
		[HttpGet("UsersAsync")]
		public async Task<List<UserSummaryDto>> GetUsersAsync()
		{
			return await _mediator.Send(new GetUsersQuery());
		}

		// Admin: make a user a Patient or Doctor and link the record they act for. Every change is logged.
		[Authorize(Policy = AppPolicies.ManageDirectory)]
		[HttpPut("{id}/RoleAsync")]
		public async Task<IActionResult> AssignRoleAsync(Guid id, [FromBody] AssignRoleCommand command)
		{
			if (User.GetUserId() is not Guid actingUserId)
			{
				return Forbid();
			}

			command.TargetUserId = id;
			command.ActingUserId = actingUserId;

			try
			{
				return Ok(await _mediator.Send(command));
			}
			catch (KeyNotFoundException)
			{
				return NotFound();
			}
			catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
			{
				return BadRequest(ex.Message);
			}
		}

		// Admin: get a 15-minute token that acts as another user. Writes made with it are audit-logged.
		[Authorize(Policy = AppPolicies.Impersonate)]
		[HttpPost("{id}/ImpersonateAsync")]
		public async Task<IActionResult> ImpersonateAsync(Guid id)
		{
			if (User.GetUserId() is not Guid adminUserId || User.GetImpersonatorId() is not null)
			{
				return Forbid();
			}

			try
			{
				return Ok(await _mediator.Send(new ImpersonateUserCommand(adminUserId, id)));
			}
			catch (KeyNotFoundException)
			{
				return NotFound();
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(ex.Message);
			}
		}

		// Admin: disable a doctor or patient login. It can't sign in, and is deleted for good with its linked
		// record once it has stayed disabled for AccountRemoval:GraceDays (10 by default).
		[Authorize(Policy = AppPolicies.DisableAccounts)]
		[HttpPost("{id}/DisableAsync")]
		public Task<IActionResult> DisableAsync(Guid id) => SetEnabled(id, enabled: false);

		// Admin: re-enable a disabled login before it is purged.
		[Authorize(Policy = AppPolicies.DisableAccounts)]
		[HttpPost("{id}/EnableAsync")]
		public Task<IActionResult> EnableAsync(Guid id) => SetEnabled(id, enabled: true);

		// Immediate permanent deletion is closed over HTTP (AppPolicies.HardDelete); the scheduled purge deletes instead.
		[Authorize(Policy = AppPolicies.HardDelete)]
		[HttpDelete("{id}/RemoveUserAsync")]
		public async Task<IActionResult> RemoveUserAsync(Guid id)
		{
			await _mediator.Send(new RemoveUserCommand { UserId = id });
			return Ok("Deleted");
		}

		private async Task<IActionResult> SetEnabled(Guid id, bool enabled)
		{
			if (User.GetUserId() is not Guid actingUserId)
			{
				return Forbid();
			}

			try
			{
				return Ok(await _mediator.Send(new SetAccountEnabledCommand(actingUserId, id, enabled)));
			}
			catch (KeyNotFoundException)
			{
				return NotFound();
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(ex.Message);
			}
		}
	}
}
