using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Entities;

namespace AuthenticationMicroservice.Interfaces
{
    public interface IAuth
    {
		Task<User> AddUser(User user);
		Task<string> Login(LoginRequest loginRequest);
	}
}