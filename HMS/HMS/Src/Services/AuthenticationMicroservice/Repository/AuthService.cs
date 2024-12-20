using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthenticationMicroservice.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AuthenticationMicroservice.Repository
{
	public class AuthService : IAuth
	{
		private readonly CosmosDbContext _context;
		private readonly IConfiguration _configuration;


		public AuthService(CosmosDbContext context, IConfiguration configuration)
		{
			_context = context;
			_configuration = configuration;
		}
		public async Task<User> RegistorUser(User user)
		{
			var addedUser = _context.Users.Add(user);
			await _context.SaveChangesAsync();
			return addedUser.Entity;
		}
		public async Task<User?> GetUserById(Guid Id)
		{
			var user = await _context.Users.FindAsync(Id);
			return user;
		}

		public async Task<string> Login(LoginRequest loginRequest)
		{
			if (loginRequest.Email != null && loginRequest.password != null)
			{
				var user = await _context.Users
					.FirstOrDefaultAsync(s => s.Email == loginRequest.Email && s.Password == loginRequest.password);

				if (user != null)
				{
#pragma warning disable CS8604 // Possible null reference argument.
					var claims = new List<Claim> {
				new(JwtRegisteredClaimNames.Sub, _configuration["Jwt:Subject"]),
				new("Id", user.Id.ToString()),
				new("UserName", user.Name)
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
					throw new ArgumentException("User is not valid");
				}
			}
			else
			{
				throw new ArgumentException("Credentials are not valid");
			}
		}



		public async Task RemoveUser(Guid Id)
		{
			var user = await _context.Users.FindAsync(Id);
			if (user is not null)
			{
				_context.Users.Remove(user);
				await _context.SaveChangesAsync();
			}
			else
			{
				throw new ArgumentNullException(nameof(Id), "PatientID not Found");
			}
		}
	}
}

