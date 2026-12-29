using AuthenticationMicroservice.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthenticationMicroservice.Repository
{
	public static class UserLookup
	{
		// Case-insensitive, so Asha@Test.com and asha@test.com are one account. Older logins may be stored with capitals,
		// so both sides are lowered. Cosmos runs this as LOWER(c.Email) = @email, a scan of the Users container: fine at
		// demo size (a few RU), but worth a stored normalized-email field if the container grows to many thousands.
		public static Task<User?> FindUserByEmailAsync(this CosmosDbContext context, string email, CancellationToken cancellationToken)
		{
			var normalized = AuthService.NormalizeEmail(email);
			return context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken);
		}
	}
}
