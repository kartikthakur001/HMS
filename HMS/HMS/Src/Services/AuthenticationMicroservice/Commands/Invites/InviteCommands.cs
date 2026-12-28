using System.Text.Json.Serialization;
using AuthenticationMicroservice.Invites;
using FluentValidation;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	public record InviteDoctorCommand([property: JsonRequired] Guid DoctorId, string Name, string Email) : IRequest<InviteResult>;

	public record ResendInviteCommand(Guid UserId) : IRequest<InviteResult>;

	/// <summary>Returns false if the link is wrong, expired or already used.</summary>
	public record SetPasswordCommand(string Token, string Password) : IRequest<bool>;

	public class InviteDoctorCommandValidator : AbstractValidator<InviteDoctorCommand>
	{
		public InviteDoctorCommandValidator()
		{
			RuleFor(c => c.DoctorId).NotEmpty();
			RuleFor(c => c.Name).NotEmpty().MaximumLength(25);
			RuleFor(c => c.Email).NotEmpty().MaximumLength(100).EmailAddress();
		}
	}

	public class SetPasswordCommandValidator : AbstractValidator<SetPasswordCommand>
	{
		public SetPasswordCommandValidator()
		{
			RuleFor(c => c.Token).NotEmpty().MaximumLength(200);
			RuleFor(c => c.Password)
				.NotEmpty()
				.MinimumLength(7).WithMessage("Password must be at least 7 characters")
				.MaximumLength(128).WithMessage("Password must be at most 128 characters");
		}
	}

	public class InviteCommandHandlers :
		IRequestHandler<InviteDoctorCommand, InviteResult>,
		IRequestHandler<ResendInviteCommand, InviteResult>,
		IRequestHandler<SetPasswordCommand, bool>
	{
		private readonly DoctorInvites _invites;

		public InviteCommandHandlers(DoctorInvites invites)
		{
			_invites = invites;
		}

		public Task<InviteResult> Handle(InviteDoctorCommand request, CancellationToken cancellationToken) =>
			_invites.InviteAsync(request.DoctorId, request.Name, request.Email, cancellationToken);

		public Task<InviteResult> Handle(ResendInviteCommand request, CancellationToken cancellationToken) =>
			_invites.ResendAsync(request.UserId, cancellationToken);

		public Task<bool> Handle(SetPasswordCommand request, CancellationToken cancellationToken) =>
			_invites.AcceptAsync(request.Token, request.Password, cancellationToken);
	}
}
