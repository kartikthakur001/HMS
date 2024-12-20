using MediatR;

namespace AuthenticationMicroservice.Commands
{

	public class ValidateUserCommand() : IRequest<string>
	{
		public string Email { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;
	}
}
