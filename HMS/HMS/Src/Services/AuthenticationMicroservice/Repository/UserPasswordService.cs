using System.Security.Cryptography;
using System.Text;
using AuthenticationMicroservice.Entities;
using Microsoft.AspNetCore.Identity;

namespace AuthenticationMicroservice.Repository
{
	public enum PasswordCheck
	{
		Failed,
		Success,

		/// <summary>The password matched, but the stored value is plain text or an older hash format; save a fresh hash.</summary>
		SuccessRehashNeeded,
	}

	/// <summary>
	/// Hashes and checks passwords with ASP.NET Core Identity's PasswordHasher
	/// (PBKDF2-HMAC-SHA512 with a random salt in .NET 8), and recognises the plain-text
	/// passwords stored before hashing was added.
	/// </summary>
	public class UserPasswordService
	{
		private readonly PasswordHasher<User> _hasher = new();

		public void SetPassword(User user, string password)
		{
			user.SetPasswordHash(_hasher.HashPassword(user, password));
		}

		public PasswordCheck Check(User user, string providedPassword)
		{
			if (string.IsNullOrEmpty(user.PasswordHash) || string.IsNullOrEmpty(providedPassword))
			{
				return PasswordCheck.Failed;
			}

			if (user.PasswordHashVersion is null)
			{
				// Legacy document: the stored value is the password itself. Compare in constant time.
				var stored = Encoding.UTF8.GetBytes(user.PasswordHash);
				var provided = Encoding.UTF8.GetBytes(providedPassword);
				return CryptographicOperations.FixedTimeEquals(stored, provided)
					? PasswordCheck.SuccessRehashNeeded
					: PasswordCheck.Failed;
			}

			return _hasher.VerifyHashedPassword(user, user.PasswordHash, providedPassword) switch
			{
				PasswordVerificationResult.Success => PasswordCheck.Success,
				PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
				_ => PasswordCheck.Failed,
			};
		}
	}
}
