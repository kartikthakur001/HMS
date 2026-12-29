using System.Text.Json.Serialization;
using AuthenticationMicroservice.Passwords;
using AuthenticationMicroservice.Repository;
using FluentValidation;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	/// <summary>Returns false if no reset link can be sent to anyone right now. Says nothing about this email.</summary>
	public record ForgotPasswordCommand(string Email) : IRequest<bool>;

	/// <summary>Returns false if the link is wrong, expired or already used.</summary>
	public record ResetPasswordCommand(string Token, string Password) : IRequest<bool>;

	/// <summary>Returns a token for the caller's new session.</summary>
	public record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IRequest<string>
	{
		/// <summary>Set by the controller from the caller's token, never from the body.</summary>
		[JsonIgnore]
		public Guid UserId { get; init; }
	}

	public static class PasswordRules
	{
		public static IRuleBuilderOptions<T, string> NewPassword<T>(this IRuleBuilder<T, string> rule) => rule
			.NotEmpty()
			.MinimumLength(7).WithMessage("Password must be at least 7 characters")
			.MaximumLength(128).WithMessage("Password must be at most 128 characters");
	}

	public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
	{
		public ForgotPasswordCommandValidator()
		{
			RuleFor(c => c.Email).NotEmpty().MaximumLength(100).EmailAddress();
		}
	}

	public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
	{
		public ResetPasswordCommandValidator()
		{
			RuleFor(c => c.Token).NotEmpty().MaximumLength(200);
			RuleFor(c => c.Password).NewPassword();
		}
	}

	public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
	{
		public ChangePasswordCommandValidator()
		{
			RuleFor(c => c.CurrentPassword).NotEmpty().MaximumLength(128);
			RuleFor(c => c.NewPassword).NewPassword();
			RuleFor(c => c.NewPassword).NotEqual(c => c.CurrentPassword)
				.WithMessage("The new password must be different from the current one");
		}
	}

	public class PasswordCommandHandlers :
		IRequestHandler<ForgotPasswordCommand, bool>,
		IRequestHandler<ResetPasswordCommand, bool>,
		IRequestHandler<ChangePasswordCommand, string>
	{
		private readonly PasswordResets _resets;
		private readonly PasswordResetQueue _queue;
		private readonly IAuth _auth;
		private readonly ILogger<PasswordCommandHandlers> _logger;

		public PasswordCommandHandlers(PasswordResets resets, PasswordResetQueue queue, IAuth auth, ILogger<PasswordCommandHandlers> logger)
		{
			_resets = resets;
			_queue = queue;
			_auth = auth;
			_logger = logger;
		}

		public Task<bool> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
		{
			if (!_resets.IsAvailable)
			{
				_logger.LogError("Password reset refused: Gmail or Invites:FrontendUrl is not configured");
				return Task.FromResult(false);
			}

			if (!_queue.TryAdd(request.Email))
			{
				_logger.LogError("Password reset refused: {Capacity} requests are already waiting", PasswordResetQueue.Capacity);
				return Task.FromResult(false);
			}

			return Task.FromResult(true);
		}

		public Task<bool> Handle(ResetPasswordCommand request, CancellationToken cancellationToken) =>
			_resets.ResetAsync(request.Token, request.Password, cancellationToken);

		public Task<string> Handle(ChangePasswordCommand request, CancellationToken cancellationToken) =>
			_auth.ChangePassword(request.UserId, request.CurrentPassword, request.NewPassword, cancellationToken);
	}
}
