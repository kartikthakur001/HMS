using System.Globalization;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Invites;
using AuthenticationMicroservice.Passwords;
using AuthenticationMicroservice.Queries;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AuthenticationMicroservice.Controllers
{
	[ApiController]
	[Route("[controller]")]
	public class AuthController : ControllerBase
	{
		private readonly IMediator _mediator;

		private readonly LoginThrottle _throttle;
		private readonly ILogger<AuthController> _logger;

		public AuthController(IMediator mediator, LoginThrottle throttle, ILogger<AuthController> logger)
		{
			_mediator = mediator;
			_throttle = throttle;
			_logger = logger;
		}

		// Login: returns a JWT carrying the user's role and linked record ids.
		// A refused sign-in (unknown email, wrong password, disabled account) is a 401 with one generic message;
		// anything else that goes wrong stays a 500. Too many attempts is a 429 with Retry-After (see LoginThrottle).
		[AllowAnonymous]
		[HttpPost("ValidateUserAsync")]
		[ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
		public async Task<ActionResult<string>> ValidateUserAsync([FromBody] ValidateUserCommand command, CancellationToken cancellationToken = default)
		{
			var clientIp = HttpContext.Connection.RemoteIpAddress;
			if (!_throttle.TryAcquire(clientIp, command.Email, out var retryAfter))
			{
				_logger.LogWarning("Sign-in throttled for client {ClientIp}", clientIp);
				return TooManyRequests(retryAfter, LoginThrottle.PublicMessage);
			}

			try
			{
				return await _mediator.Send(command, cancellationToken);
			}
			catch (InvalidCredentialsException ex)
			{
				LoginThrottle.RecordFailure();
				_logger.LogWarning(ex, "Sign-in failed for client {ClientIp}: {Reason}", clientIp, ex.Reason);
				return Unauthorized(new ProblemDetails
				{
					Status = StatusCodes.Status401Unauthorized,
					Title = InvalidCredentialsException.PublicMessage,
				});
			}
		}

		// Patient sign-up from the login page: creates the patient record and a linked Patient login, and returns a
		// JWT so the patient is signed in straight away. Never accepts a role. Rate-limited per client IP.
		[AllowAnonymous]
		[EnableRateLimiting(SignUpRateLimit.PolicyName)]
		[HttpPost("SignUpPatientAsync")]
		[ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
		[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
		[ProducesResponseType(StatusCodes.Status429TooManyRequests)]
		public async Task<ActionResult<string>> SignUpPatientAsync([FromBody] RegisterPatientCommand command, CancellationToken cancellationToken = default)
		{
			try
			{
				return await _mediator.Send(command, cancellationToken);
			}
			catch (EmailAlreadyRegisteredException)
			{
				return Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = EmailAlreadyRegisteredException.PublicMessage,
				});
			}
		}

		// Creates a bare Patient login with no linked record. The admin uses it to create doctor logins (then assigns
		// the Doctor role). Anonymous callers share the sign-up rate limit; the admin is not limited.
		[AllowAnonymous]
		[EnableRateLimiting(SignUpRateLimit.PolicyName)]
		[HttpPost("RegistorUserAsync")]
		public async Task<Guid> RegistorUserAsync([FromBody] RegistorUserCommand user, CancellationToken cancellationToken = default)
		{
			return await _mediator.Send(user, cancellationToken);
		}

		// Admin: create a doctor's login from an email address and send the set-password link. For a login still
		// waiting on its invite, the same call corrects the email and sends a new link.
		[Authorize(Policy = AppPolicies.ManageDirectory)]
		[HttpPost("InviteDoctorAsync")]
		public Task<IActionResult> InviteDoctorAsync([FromBody] InviteDoctorCommand command, CancellationToken cancellationToken = default) => Invite(command, cancellationToken);

		// Admin: send a new link, which voids the previous one.
		[Authorize(Policy = AppPolicies.ManageDirectory)]
		[HttpPost("{id}/ResendInviteAsync")]
		public Task<IActionResult> ResendInviteAsync(Guid id, CancellationToken cancellationToken = default) => Invite(new ResendInviteCommand(id), cancellationToken);

		// The invited doctor sets a password with the token from their email. Rate-limited like sign-up.
		[AllowAnonymous]
		[EnableRateLimiting(SignUpRateLimit.PolicyName)]
		[HttpPost("SetPasswordAsync")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status429TooManyRequests)]
		public async Task<IActionResult> SetPasswordAsync([FromBody] SetPasswordCommand command, CancellationToken cancellationToken = default)
		{
			if (await _mediator.Send(command, cancellationToken))
			{
				return NoContent();
			}

			return BadRequest(new ProblemDetails
			{
				Status = StatusCodes.Status400BadRequest,
				Title = "This link is wrong, has expired or was already used. Ask your admin to send a new one.",
			});
		}

		// Forgot password. The answer is the same 202 whether or not the email has an account: the lookup and the email
		// happen after the response (see PasswordResetWorker), so its timing gives nothing away either. The 429 and 503
		// refusals don't depend on the account.
		[AllowAnonymous]
		[HttpPost("ForgotPasswordAsync")]
		[ProducesResponseType(StatusCodes.Status202Accepted)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
		public async Task<IActionResult> ForgotPasswordAsync([FromBody] ForgotPasswordCommand command, [FromServices] PasswordThrottle passwordThrottle, CancellationToken cancellationToken = default)
		{
			var clientIp = HttpContext.Connection.RemoteIpAddress;
			if (!passwordThrottle.TryAcquireResetRequest(clientIp, command.Email, out var retryAfter))
			{
				_logger.LogWarning("Password reset request throttled for client {ClientIp}", clientIp);
				return TooManyRequests(retryAfter, "Too many reset requests. Use the newest link we sent, or try again later.");
			}

			if (await _mediator.Send(command, cancellationToken))
			{
				return Accepted();
			}

			return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
			{
				Status = StatusCodes.Status503ServiceUnavailable,
				Title = "Reset emails can't be sent right now. Try again later.",
			});
		}

		// Sets a new password with the token from the reset email and ends every session. Rate-limited like sign-up.
		[AllowAnonymous]
		[EnableRateLimiting(SignUpRateLimit.PolicyName)]
		[HttpPost("ResetPasswordAsync")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status429TooManyRequests)]
		public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordCommand command, CancellationToken cancellationToken = default)
		{
			if (await _mediator.Send(command, cancellationToken))
			{
				return NoContent();
			}

			return BadRequest(new ProblemDetails
			{
				Status = StatusCodes.Status400BadRequest,
				Title = "This link is wrong, has expired or was already used. Ask for a new one.",
			});
		}

		// Change password while signed in. Ends every session, and returns a new token so that this one can continue.
		// Closed to an impersonating admin: only the owner may choose the password.
		[Authorize(Roles = AppRoles.PatientOrDoctor)]
		[HttpPost("ChangePasswordAsync")]
		[ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status403Forbidden)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
		[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
		public async Task<ActionResult<string>> ChangePasswordAsync([FromBody] ChangePasswordCommand command, [FromServices] PasswordThrottle passwordThrottle, CancellationToken cancellationToken = default)
		{
			if (User.GetUserId() is not Guid userId || User.GetImpersonatorId() is not null)
			{
				return Forbid();
			}

			if (!passwordThrottle.TryAcquireChange(userId, out var retryAfter))
			{
				_logger.LogWarning("Password change throttled for user {UserId}", userId);
				return TooManyRequests(retryAfter, "Too many tries. Try again in a few minutes.");
			}

			try
			{
				return await _mediator.Send(command with { UserId = userId }, cancellationToken);
			}
			catch (InvalidCredentialsException)
			{
				// 400, not 401: the session is still good, only the typed password is wrong.
				return BadRequest(new ProblemDetails
				{
					Status = StatusCodes.Status400BadRequest,
					Title = "Your current password is wrong.",
				});
			}
			catch (DbUpdateConcurrencyException)
			{
				return Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "Your account was changed at the same time. Try again.",
				});
			}
		}

		// Admin: list every login with its role and linked record.
		[Authorize(Roles = AppRoles.Admin)]
		[HttpGet("UsersAsync")]
		public async Task<List<UserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default)
		{
			return await _mediator.Send(new GetUsersQuery(), cancellationToken);
		}

		// Admin: the latest writes made by the admin, directly or while impersonating.
		[Authorize(Roles = AppRoles.Admin)]
		[HttpGet("ActivityAsync")]
		public Task<List<AuditEntry>> GetActivityAsync(CancellationToken cancellationToken = default) => _mediator.Send(new GetActivityQuery(), cancellationToken);

		// Admin: make a user a Patient or Doctor and link the record they act for. Every change is logged.
		[Authorize(Policy = AppPolicies.ManageDirectory)]
		[HttpPut("{id}/RoleAsync")]
		public async Task<IActionResult> AssignRoleAsync(Guid id, [FromBody] AssignRoleCommand command, CancellationToken cancellationToken = default)
		{
			if (User.GetUserId() is not Guid actingUserId)
			{
				return Forbid();
			}

			command.TargetUserId = id;
			command.ActingUserId = actingUserId;

			try
			{
				return Ok(await _mediator.Send(command, cancellationToken));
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
		public async Task<IActionResult> ImpersonateAsync(Guid id, CancellationToken cancellationToken = default)
		{
			if (User.GetUserId() is not Guid adminUserId || User.GetImpersonatorId() is not null)
			{
				return Forbid();
			}

			try
			{
				return Ok(await _mediator.Send(new ImpersonateUserCommand(adminUserId, id), cancellationToken));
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
		public Task<IActionResult> DisableAsync(Guid id, CancellationToken cancellationToken = default) => SetEnabled(id, enabled: false, cancellationToken);

		// Admin: re-enable a disabled login before it is purged.
		[Authorize(Policy = AppPolicies.DisableAccounts)]
		[HttpPost("{id}/EnableAsync")]
		public Task<IActionResult> EnableAsync(Guid id, CancellationToken cancellationToken = default) => SetEnabled(id, enabled: true, cancellationToken);

		// Immediate permanent deletion is closed over HTTP (AppPolicies.HardDelete); the scheduled purge deletes instead.
		[Authorize(Policy = AppPolicies.HardDelete)]
		[HttpDelete("{id}/RemoveUserAsync")]
		public async Task<IActionResult> RemoveUserAsync(Guid id, CancellationToken cancellationToken = default)
		{
			await _mediator.Send(new RemoveUserCommand { UserId = id }, cancellationToken);
			return Ok("Deleted");
		}

		private ObjectResult TooManyRequests(TimeSpan retryAfter, string message)
		{
			Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
			return StatusCode(StatusCodes.Status429TooManyRequests, new ProblemDetails
			{
				Status = StatusCodes.Status429TooManyRequests,
				Title = message,
			});
		}

		private async Task<IActionResult> Invite(IRequest<InviteResult> command, CancellationToken cancellationToken)
		{
			try
			{
				return Ok(await _mediator.Send(command, cancellationToken));
			}
			catch (KeyNotFoundException)
			{
				return NotFound();
			}
			catch (EmailAlreadyRegisteredException)
			{
				return Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = EmailAlreadyRegisteredException.PublicMessage,
				});
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(ex.Message);
			}
		}

		private async Task<IActionResult> SetEnabled(Guid id, bool enabled, CancellationToken cancellationToken)
		{
			if (User.GetUserId() is not Guid actingUserId)
			{
				return Forbid();
			}

			try
			{
				return Ok(await _mediator.Send(new SetAccountEnabledCommand(actingUserId, id, enabled), cancellationToken));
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
