using AuthenticationMicroservice.Entities;

namespace AuthenticationMicroservice.Repository
{
	public interface IAuth
	{
		/// <summary>Creates a Patient account. Throws if the email is already registered.</summary>
		Task<Guid> RegistorUser(string name, string email, string password, CancellationToken cancellationToken = default);

		/// <summary>True if a login already uses this email, compared case-insensitively.</summary>
		Task<bool> IsEmailRegistered(string email, CancellationToken cancellationToken = default);

		/// <summary>
		/// Patient self sign-up: creates a Patient login linked to <paramref name="patientId"/> and returns a signed JWT.
		/// Throws <see cref="EmailAlreadyRegisteredException"/> if the email is taken.
		/// </summary>
		Task<string> RegisterLinkedPatient(string name, string email, string password, Guid patientId, CancellationToken cancellationToken = default);

		/// <summary>Returns a signed JWT, or throws <see cref="ArgumentException"/> for bad credentials.</summary>
		Task<string> Login(LoginRequest loginRequest, CancellationToken cancellationToken = default);

		/// <summary>
		/// Replaces the password, ends every session issued so far and returns a token for a new one. Throws
		/// <see cref="InvalidCredentialsException"/> if <paramref name="currentPassword"/> is wrong.
		/// </summary>
		Task<string> ChangePassword(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

		Task<User?> GetUserById(Guid Id, CancellationToken cancellationToken = default);

		Task<IReadOnlyList<User>> GetUsers(CancellationToken cancellationToken = default);

		/// <summary>Changes a user's role and linked record. Throws <see cref="InvalidOperationException"/> for a disallowed change.</summary>
		Task<User> AssignRole(Guid actingUserId, Guid targetUserId, string role, Guid? patientId, Guid? doctorId, CancellationToken cancellationToken = default);

		/// <summary>Creates the configured admin account if no account uses that email. Returns true if it created one.</summary>
		Task<bool> EnsureAdmin(string name, string email, string password, CancellationToken cancellationToken = default);

		/// <summary>
		/// Returns a short-lived token that acts as <paramref name="targetUserId"/> and also names the admin.
		/// Throws <see cref="InvalidOperationException"/> when the target is the caller or an admin.
		/// </summary>
		Task<string> Impersonate(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default);

		/// <summary>Disables a doctor or patient login. Throws <see cref="InvalidOperationException"/> for the caller's own or an admin account.</summary>
		Task<User> Disable(Guid actingUserId, Guid targetUserId, CancellationToken cancellationToken = default);

		/// <summary>Re-enables a disabled login, cancelling its scheduled purge.</summary>
		Task<User> Enable(Guid actingUserId, Guid targetUserId, CancellationToken cancellationToken = default);

		/// <summary>Logins disabled at or before <paramref name="cutoffUtc"/>: the ones due for purging.</summary>
		Task<IReadOnlyList<User>> GetUsersDisabledBefore(DateTime cutoffUtc, CancellationToken cancellationToken = default);

		/// <summary>Doctor records whose linked login is disabled.</summary>
		Task<IReadOnlySet<Guid>> GetDisabledDoctorIds(CancellationToken cancellationToken = default);

		/// <summary>Permanently deletes a login. Throws <see cref="InvalidOperationException"/> for an admin account.</summary>
		Task RemoveUser(Guid Id, CancellationToken cancellationToken = default);
	}
}
