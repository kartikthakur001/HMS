namespace AuthenticationMicroservice.Entities
{
	// What the admin sees about a user. Never includes the password hash.
	public record UserSummaryDto(Guid Id, string Name, string Email, string Role, Guid? PatientId, Guid? DoctorId, DateTime? DisabledAt)
	{
		/// <summary>Invited, with no password set yet.</summary>
		public bool InvitePending { get; init; }

		public static UserSummaryDto From(User user) =>
			new(user.Id, user.Name, user.Email, user.GetEffectiveRole(), user.PatientId, user.DoctorId, user.DisabledAt) { InvitePending = user.IsInvitePending };
	}
}
