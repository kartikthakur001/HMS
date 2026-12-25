using System.Text.Json.Serialization;
using AuthenticationMicroservice.Entities;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	// Sets a user's role and the patient or doctor record the login acts for.
	public class AssignRoleCommand : IRequest<UserSummaryDto>
	{
		public string Role { get; set; } = string.Empty;

		/// <summary>Only for the Patient role: the patient record this login may see and book for.</summary>
		public Guid? PatientId { get; set; }

		/// <summary>Only for the Doctor role: the doctor record this login acts as.</summary>
		public Guid? DoctorId { get; set; }

		// Set by the controller from the route and the caller's token, never from the request body.
		[JsonIgnore]
		public Guid TargetUserId { get; set; }

		[JsonIgnore]
		public Guid ActingUserId { get; set; }
	}
}
