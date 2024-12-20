using AuthenticationMicroservice.Entities;

namespace AuthenticationMicroservice.Repository
{
	public interface IAuth
	{
		Task<User> RegistorUser(User user);
		Task<string> Login(LoginRequest loginRequest);
		Task<User?> GetUserById(Guid Id);
		Task RemoveUser(Guid Id);
	}
}