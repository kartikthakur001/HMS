using Common.Authorization;

namespace AuthenticationMicroservice.Entities
{
	// Represents a login account. Clinical data lives in the Patient and Doctor services;
	// PatientId and DoctorId link this login to the record it may act for.
	public class User
	{
		/// <summary>Value of <see cref="PasswordHashVersion"/> for hashes made by ASP.NET Core's PasswordHasher.</summary>
		public const int CurrentPasswordHashVersion = 1;

		public Guid Id { get; set; }

		public string Name { get; private set; } = string.Empty;

		public string Email { get; private set; } = string.Empty;

		/// <summary>
		/// The PasswordHasher output. Stored in the existing "Password" JSON field so old documents still load;
		/// in documents written before hashing was added, that field holds the plain-text password and
		/// <see cref="PasswordHashVersion"/> is missing.
		/// </summary>
		public string PasswordHash { get; private set; } = string.Empty;

		/// <summary>Null means <see cref="PasswordHash"/> is a legacy plain-text password that must be rehashed on next login.</summary>
		public int? PasswordHashVersion { get; private set; }

		/// <summary>Null for users created before roles existed; read through <see cref="GetEffectiveRole"/>.</summary>
		public string? Role { get; private set; }

		public Guid? PatientId { get; private set; }

		public Guid? DoctorId { get; private set; }

		/// <summary>
		/// When the admin disabled this login (UTC), or null if it's active. A disabled login can't sign in and is
		/// purged, with its linked patient or doctor record, once it has stayed disabled for the grace period.
		/// </summary>
		public DateTime? DisabledAt { get; private set; }

		public bool IsDisabled => DisabledAt is not null;

		/// <summary>SHA-256 of the current invite token, or null if no link is outstanding. The token is never stored.</summary>
		public string? InviteTokenHash { get; private set; }

		public DateTime? InviteExpiresAt { get; private set; }

		/// <summary>True for an invited login that has not set a password yet, with or without a working link.</summary>
		public bool IsInvitePending => PasswordHash.Length == 0;

		/// <summary>SHA-256 of the current password reset token, or null if no link is outstanding. The token is never stored.</summary>
		public string? ResetTokenHash { get; private set; }

		public DateTime? ResetExpiresAt { get; private set; }

		/// <summary>
		/// Goes up by one each time the password is changed or reset. Every token carries the value it was issued under,
		/// and one with a lower value is refused. Null (users stored before this existed) reads as 0.
		/// </summary>
		public int? SessionVersion { get; private set; }

		// Used by EF Core when loading from Cosmos DB.
		private User() { }

		// The parameter names deliberately don't match the property names. If they did, EF Core would call this
		// constructor when loading, and legacy documents with no role would fail the role check below.
		public User(string displayName, string emailAddress, string initialRole)
		{
			if (!AppRoles.IsKnown(initialRole))
			{
				throw new ArgumentException($"Unknown role '{initialRole}'.", nameof(initialRole));
			}

			Name = displayName;
			Email = emailAddress;
			Role = initialRole;
		}

		/// <summary>Legacy users with no stored role are treated as patients, the least-privileged role.</summary>
		public string GetEffectiveRole() => Role ?? AppRoles.Default;

		public void SetPasswordHash(string passwordHash)
		{
			PasswordHash = passwordHash;
			PasswordHashVersion = CurrentPasswordHashVersion;
		}

		/// <summary>Replaces any earlier link.</summary>
		public void SetInvite(string tokenHash, DateTime expiresAtUtc)
		{
			InviteTokenHash = tokenHash;
			InviteExpiresAt = expiresAtUtc;
		}

		public void ClearInvite()
		{
			InviteTokenHash = null;
			InviteExpiresAt = null;
		}

		/// <summary>Replaces any earlier link.</summary>
		public void SetReset(string tokenHash, DateTime expiresAtUtc)
		{
			ResetTokenHash = tokenHash;
			ResetExpiresAt = expiresAtUtc;
		}

		/// <summary>
		/// Call after the owner picks a new password: refuses every token issued so far and voids any reset link.
		/// </summary>
		public void EndSessions()
		{
			SessionVersion = GetSessionVersion() + 1;
			ResetTokenHash = null;
			ResetExpiresAt = null;
		}

		public int GetSessionVersion() => SessionVersion ?? 0;

		public void ChangeEmail(string emailAddress)
		{
			Email = emailAddress;
		}

		public void Disable(DateTime utcNow)
		{
			DisabledAt ??= utcNow;
		}

		public void Enable()
		{
			DisabledAt = null;
		}

		/// <summary>
		/// Sets the role and the record this login acts for. A Patient may only link a patient record and a
		/// Doctor only a doctor record; Admin links neither.
		/// </summary>
		public void AssignRole(string role, Guid? patientId, Guid? doctorId)
		{
			if (!AppRoles.IsKnown(role))
			{
				throw new ArgumentException($"Unknown role '{role}'.", nameof(role));
			}

			if (role != AppRoles.Patient && patientId is not null)
			{
				throw new ArgumentException("Only a Patient can be linked to a patient record.", nameof(patientId));
			}

			if (role != AppRoles.Doctor && doctorId is not null)
			{
				throw new ArgumentException("Only a Doctor can be linked to a doctor record.", nameof(doctorId));
			}

			Role = role;
			PatientId = patientId;
			DoctorId = doctorId;
		}
	}
}
