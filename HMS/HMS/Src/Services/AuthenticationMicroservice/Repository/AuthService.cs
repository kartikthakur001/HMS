using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthenticationMicroservice.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AuthenticationMicroservice.Repository
{
	// Implementation of the authentication service
	public class AuthService : IAuth
	{
		// Instance of CosmosDbContext for database operations
		private readonly CosmosDbContext _context;

		// Instance of IConfiguration for accessing configuration settings
		private readonly IConfiguration _configuration;

		// Constructor to initialize the service with dependencies
		public AuthService(CosmosDbContext context, IConfiguration configuration)
		{
			_context = context;
			_configuration = configuration;
		}

		// Method to register a new user
		public async Task<Guid> RegistorUser(User user)
		{
			// Add the user to the database context
			var addedUser = _context.Users.Add(user);
			// Save changes to the database
			await _context.SaveChangesAsync();
			// Return the added user entity
			return addedUser.Entity.Id;	
		}

		// Method to get a user by ID
		public async Task<User?> GetUserById(Guid Id)
		{
			// Find the user by ID in the database context
			var user = await _context.Users.FindAsync(Id);
			// Return the user entity if found
			return user;
		}

		// Method to handle user login
		public async Task<string> Login(LoginRequest loginRequest)
		{
			if (loginRequest.Email != null && loginRequest.Password != null)
			{
				var user = await _context.Users
					.FirstOrDefaultAsync(s => s.Email == loginRequest.Email && s.Password == loginRequest.Password);

				if (user != null)
				{
					var claims = new List<Claim> {
							 new(JwtRegisteredClaimNames.Sub, _configuration["Jwt:Subject"] ?? throw new ArgumentNullException(nameof(loginRequest))),
							 new("Id", user.Id.ToString()),
							 new("UserName", user.Name)};

					var jwtKey = _configuration["Jwt:Key"] ?? throw new ArgumentNullException("Jwt:Key");
					var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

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
					throw new ArgumentException("Invalid user credentials");
				}
			}
			else
			{
				throw new ArgumentException("Invalid login credentials");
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
				throw new ArgumentNullException(nameof(Id), "UserId not Found");
			}
		}
	}
}
