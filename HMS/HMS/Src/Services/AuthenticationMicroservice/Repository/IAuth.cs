using AuthenticationMicroservice.Entities;

namespace AuthenticationMicroservice.Repository
{
	public interface IAuth
	{
		/// <summary>Creates a Patient account. Throws if the email is already registered.</summary>
		Task<Guid> RegistorUser(string name, string email, string password);

		/// <summary>True if a login already uses this email, compared case-insensitively.</summary>
		Task<bool> IsEmailRegistered(string email);

		/// <summary>
		/// Patient self sign-up: creates a Patient login linked to <paramref name="patientId"/> and returns a signed JWT.
		/// Throws <see cref="EmailAlreadyRegisteredException"/> if the email is taken.
		/// </summary>
		Task<string> RegisterLinkedPatient(string name, string email, string password, Guid patientId);

		/// <summary>Returns a signed JWT, or throws <see cref="ArgumentException"/> for bad credentials.</summary>
		Task<string> Login(LoginRequest loginRequest);

		Task<User?> GetUserById(Guid Id);

		Task<IReadOnlyList<User>> GetUsers();

		/// <summary>Changes a user's role and linked record. Throws <see cref="InvalidOperationException"/> for a disallowed change.</summary>
		Task<User> AssignRole(Guid actingUserId, Guid targetUserId, string role, Guid? patientId, Guid? doctorId);

		/// <summary>Creates the configured admin account if no account uses that email. Returns true if it created one.</summary>
		Task<bool> EnsureAdmin(string name, string email, string password);

		/// <summary>
		/// Returns a short-lived token that acts as <paramref name="targetUserId"/> and also names the admin.
		/// Throws <see cref="InvalidOperationException"/> when the target is the caller or an admin.
		/// </summary>
		Task<string> Impersonate(Guid adminUserId, Guid targetUserId);

		/// <summary>Disables a doctor or patient login. Throws <see cref="InvalidOperationException"/> for the caller's own or an admin account.</summary>
		Task<User> Disable(Guid actingUserId, Guid targetUserId);

		/// <summary>Re-enables a disabled login, cancelling its scheduled purge.</summary>
		Task<User> Enable(Guid actingUserId, Guid targetUserId);

		/// <summary>Logins disabled at or before <paramref name="cutoffUtc"/>: the ones due for purging.</summary>
		Task<IReadOnlyList<User>> GetUsersDisabledBefore(DateTime cutoffUtc);

		/// <summary>Doctor records whose linked login is disabled.</summary>
		Task<IReadOnlySet<Guid>> GetDisabledDoctorIds();

		/// <summary>Permanently deletes a login. Throws <see cref="InvalidOperationException"/> for an admin account.</summary>
		Task RemoveUser(Guid Id);
	}
}
