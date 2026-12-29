using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace AuthenticationMicroservice.Invites
{
	/// <summary>
	/// The one-time secret in an emailed link (doctor invite or password reset): "{user id}.{256 random bits}". The id makes the lookup a single point
	/// read; only the SHA-256 of the whole token is stored. A fast hash is enough because the secret is random.
	/// </summary>
	public static class OneTimeToken
	{
		private const int SecretBytes = 32;

		public static string Create(Guid userId) =>
			$"{userId:N}.{WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(SecretBytes))}";

		public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

		public static bool TryReadUserId(string? token, out Guid userId)
		{
			userId = Guid.Empty;
			var separator = token?.IndexOf('.') ?? -1;
			return separator > 0 && Guid.TryParseExact(token![..separator], "N", out userId);
		}

		public static bool Matches(string token, string storedHash) =>
			CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(token)), Encoding.ASCII.GetBytes(storedHash));
	}
}
