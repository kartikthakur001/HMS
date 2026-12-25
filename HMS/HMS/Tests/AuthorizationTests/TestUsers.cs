using AuthenticationMicroservice.Entities;

namespace AuthorizationTests
{
	public static class TestUsers
	{
		/// <summary>
		/// A user as stored before this change: plain-text password, no hash version, no role.
		/// Built by reflection because the entity no longer offers a way to create one.
		/// </summary>
		public static User Legacy(string name, string email, string plainPassword)
		{
			var user = (User)Activator.CreateInstance(typeof(User), nonPublic: true)!;
			Set(user, nameof(User.Id), Guid.NewGuid());
			Set(user, nameof(User.Name), name);
			Set(user, nameof(User.Email), email);
			Set(user, nameof(User.PasswordHash), plainPassword);
			return user;
		}

		private static void Set(User user, string property, object value) =>
			typeof(User).GetProperty(property)!.SetValue(user, value);
	}
}
