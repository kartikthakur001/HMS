using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;

namespace AuthorizationTests
{
	public class UserPasswordServiceTests
	{
		private readonly UserPasswordService _passwords = new();

		[Fact]
		public void HashedPassword_VerifiesOnlyWithTheRightPassword()
		{
			var user = new User("Asha", "asha@test.com", AppRoles.Patient);
			_passwords.SetPassword(user, "s3cret-password");

			Assert.Equal(PasswordCheck.Success, _passwords.Check(user, "s3cret-password"));
			Assert.Equal(PasswordCheck.Failed, _passwords.Check(user, "S3cret-password"));
			Assert.Equal(PasswordCheck.Failed, _passwords.Check(user, ""));
		}

		[Fact]
		public void SamePasswordTwice_GivesDifferentHashes()
		{
			var a = new User("A", "a@test.com", AppRoles.Patient);
			var b = new User("B", "b@test.com", AppRoles.Patient);
			_passwords.SetPassword(a, "same-password");
			_passwords.SetPassword(b, "same-password");

			Assert.NotEqual(a.PasswordHash, b.PasswordHash);
		}

		[Fact]
		public void LegacyPlainText_MatchesAndAsksForARehash()
		{
			var user = TestUsers.Legacy("Old", "old@test.com", "plain-password");

			Assert.Equal(PasswordCheck.SuccessRehashNeeded, _passwords.Check(user, "plain-password"));
			Assert.Equal(PasswordCheck.Failed, _passwords.Check(user, "plain-passwor"));
		}
	}
}
