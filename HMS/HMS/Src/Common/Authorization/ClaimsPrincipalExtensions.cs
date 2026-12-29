using System.Globalization;
using System.Security.Claims;

namespace Common.Authorization
{
	/// <summary>
	/// Ownership checks used inside controller actions, after the role attribute has already
	/// let the caller in. Every method treats a missing user or a missing link claim as "no".
	/// </summary>
	public static class ClaimsPrincipalExtensions
	{
		public static bool IsAdmin(this ClaimsPrincipal? user) => user?.IsInRole(AppRoles.Admin) == true;

		public static Guid? GetPatientId(this ClaimsPrincipal? user) => ReadGuid(user, AppClaims.PatientId);

		public static Guid? GetDoctorId(this ClaimsPrincipal? user) => ReadGuid(user, AppClaims.DoctorId);

		public static Guid? GetUserId(this ClaimsPrincipal? user) => ReadGuid(user, AppClaims.UserId);

		/// <summary>The admin's user id when this token came from impersonation; otherwise null.</summary>
		public static Guid? GetImpersonatorId(this ClaimsPrincipal? user) => ReadGuid(user, AppClaims.ImpersonatorId);

		/// <summary>The session version the token was issued under; 0 if it has none.</summary>
		public static int GetSessionVersion(this ClaimsPrincipal? user) =>
			int.TryParse(user?.FindFirst(AppClaims.SessionVersion)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var version) ? version : 0;

		/// <summary>True when the caller is a Patient whose linked patient record is <paramref name="patientId"/>.</summary>
		public static bool IsPatientFor(this ClaimsPrincipal? user, Guid patientId) =>
			user?.IsInRole(AppRoles.Patient) == true && user.GetPatientId() == patientId;

		/// <summary>True when the caller is a Doctor whose linked doctor record is <paramref name="doctorId"/>.</summary>
		public static bool IsDoctorFor(this ClaimsPrincipal? user, Guid doctorId) =>
			user?.IsInRole(AppRoles.Doctor) == true && user.GetDoctorId() == doctorId;

		private static Guid? ReadGuid(ClaimsPrincipal? user, string claimType)
		{
			var value = user?.FindFirst(claimType)?.Value;
			return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
		}
	}
}
