using System.Text.Json.Serialization;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	/// <summary>
	/// Patient self sign-up: creates a patient record and a Patient login linked to it, and returns a JWT so the
	/// patient is signed in straight away. There is deliberately no Role field: this path can only make patients.
	/// </summary>
	public class RegisterPatientCommand : IRequest<string>
	{
		public string Name { get; init; } = string.Empty;

		public string Email { get; init; } = string.Empty;

		public string Password { get; init; } = string.Empty;

		[JsonRequired]
		public DateOnly DateOfBirth { get; init; }

		/// <summary>"male" or "female", the values of <see cref="Common.Enums.Gender"/>.</summary>
		public string Gender { get; init; } = string.Empty;

		public string ContactNumber { get; init; } = string.Empty;
	}
}
