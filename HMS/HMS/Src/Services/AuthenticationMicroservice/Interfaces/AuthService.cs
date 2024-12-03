using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AuthenticationMicroservice.Interfaces
{
	public class AuthService : IAuth
	{
		/// <summary>
		/// Not to use suppress to much
		/// configuration should be read from mange user secrets
		/// </summary>
		private readonly CosmosDbContext _context;
		private readonly IConfiguration _configuration;


		public AuthService(CosmosDbContext context, IConfiguration configuration)
		{
			_context = context;
			_configuration = configuration;
		}
		public async Task<User> AddUser(User user)
		{
			var addedUser = _context.Users.Add(user);
			await _context.SaveChangesAsync();
			return addedUser.Entity;
		}

		public async Task<string> Login(LoginRequest loginRequest)
		{
			if (loginRequest.Email != null && loginRequest.password != null)
			{
				// Use asynchronous method FirstOrDefaultAsync
				var user = await _context.Users
					.FirstOrDefaultAsync(s => s.Email == loginRequest.Email && s.Password == loginRequest.password);

				if (user != null)
				{
#pragma warning disable CS8604 // Possible null reference argument.
					var claims = new List<Claim> {
				new Claim(JwtRegisteredClaimNames.Sub, _configuration["Jwt:Subject"]),
				new Claim("Id", user.Id.ToString()),
				new Claim("UserName", user.Name)
			};
#pragma warning restore CS8604 // Possible null reference argument.

#pragma warning disable CS8604 // Possible null reference argument.
					var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
#pragma warning restore CS8604 // Possible null reference argument.
					var signIn = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
					var token = new JwtSecurityToken(
						_configuration["Jwt:Issuer"],
						_configuration["Jwt:Audience"],
						claims,
						expires: DateTime.UtcNow.AddMinutes(60),
						signingCredentials: signIn
					);

					var jwtToken = new JwtSecurityTokenHandler().WriteToken(token);
					return jwtToken;
				}
				else
				{
					throw new Exception("User is not valid");
				}
			}
			else
			{
				throw new Exception("Credentials are not valid");
			}
		}
	}
}

