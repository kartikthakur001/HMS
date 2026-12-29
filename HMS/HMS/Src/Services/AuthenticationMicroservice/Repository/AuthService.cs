using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthenticationMicroservice.Entities;
using Common.Authorization;
using Common.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AuthenticationMicroservice.Repository
{
	// Implementation of the authentication service
	public class AuthService : IAuth
	{
		private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(60);

		// Kept short because an impersonation token can't be revoked before it expires.
		public static readonly TimeSpan ImpersonationTokenLifetime = TimeSpan.FromMinutes(15);

		private readonly CosmosDbContext _context;
		private readonly IConfiguration _configuration;
		private readonly UserPasswordService _passwords;
		private readonly AccountStatusCache _statusCache;
		private readonly ILogger<AuthService> _logger;

		public AuthService(CosmosDbContext context, IConfiguration configuration, UserPasswordService passwords, AccountStatusCache statusCache, ILogger<AuthService> logger)
		{
			_context = context;
			_configuration = configuration;
			_passwords = passwords;
			_statusCache = statusCache;
			_logger = logger;
		}

		public async Task<Guid> RegistorUser(string name, string email, string password, CancellationToken cancellationToken = default)
		{
			if (await FindByEmail(email, cancellationToken) is not null)
			{
				throw new InvalidOperationException("This email is already registered.");
			}

			// Self-registration always creates a Patient; other roles are granted by the admin.
			var user = new User(name, email, AppRoles.Patient);
			_passwords.SetPassword(user, password);

			var addedUser = _context.Users.Add(user);
			await _context.SaveChangesAsync(cancellationToken);
			return addedUser.Entity.Id;
		}

		public async Task<bool> IsEmailRegistered(string email, CancellationToken cancellationToken = default)
		{
			return await FindByEmail(email, cancellationToken) is not null;
		}

		public async Task<string> RegisterLinkedPatient(string name, string email, string password, Guid patientId, CancellationToken cancellationToken = default)
		{
			var normalizedEmail = NormalizeEmail(email);
			if (await FindByEmail(normalizedEmail, cancellationToken) is not null)
			{
				throw new EmailAlreadyRegisteredException();
			}

			var user = new User(name, normalizedEmail, AppRoles.Patient);
			user.AssignRole(AppRoles.Patient, patientId, doctorId: null);
			_passwords.SetPassword(user, password);

			_context.Users.Add(user);
			await _context.SaveChangesAsync(cancellationToken);

			return CreateToken(user, impersonatorId: null, TokenLifetime);
		}

		/// <summary>Emails are stored trimmed and lower-case by sign-up, and compared case-insensitively everywhere.</summary>
		public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

		public async Task<User?> GetUserById(Guid Id, CancellationToken cancellationToken = default)
		{
			return await _context.Users.FindAsync(new object[] { Id }, cancellationToken);
		}

		public async Task<IReadOnlyList<User>> GetUsers(CancellationToken cancellationToken = default)
		{
			return await _context.Users.ToListAsync(cancellationToken);
		}

		public async Task<string> Login(LoginRequest loginRequest, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrEmpty(loginRequest.Email) || string.IsNullOrEmpty(loginRequest.Password))
			{
				throw new InvalidCredentialsException("email or password missing");
			}

			var user = await FindByEmail(loginRequest.Email, cancellationToken);
			var check = user is null ? PasswordCheck.Failed : _passwords.Check(user, loginRequest.Password);

			if (user is null || check == PasswordCheck.Failed)
			{
				if (user is not null)
				{
					_logger.LogWarning("Wrong password for user {UserId}", user.Id);
				}

				throw new InvalidCredentialsException(user is null ? "unknown email" : "wrong password");
			}

			// Checked after the password; the response is the same as for a wrong password, and only the log says why.
			if (user.IsDisabled)
			{
				_logger.LogWarning("Sign-in refused for disabled user {UserId}", user.Id);
				throw new InvalidCredentialsException("account disabled");
			}

			if (check == PasswordCheck.SuccessRehashNeeded)
			{
				// Replaces a legacy plain-text password (or an outdated hash) the first time its owner signs in.
				_passwords.SetPassword(user, loginRequest.Password);
				await _context.SaveChangesAsync(cancellationToken);
				_logger.LogInformation("Upgraded stored password to the current hash format for user {UserId}", user.Id);
			}

			return CreateToken(user, impersonatorId: null, TokenLifetime);
		}

		public async Task<string> ChangePassword(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
		{
			var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken)
				?? throw new KeyNotFoundException($"User {userId} was not found.");

			if (_passwords.Check(user, currentPassword) == PasswordCheck.Failed)
			{
				_logger.LogWarning("Password change refused for user {UserId}: wrong current password", userId);
				throw new InvalidCredentialsException("wrong current password");
			}

			_passwords.SetPassword(user, newPassword);
			user.EndSessions();
			await _context.SaveChangesAsync(cancellationToken);
			await _statusCache.InvalidateAsync(userId);

			_logger.LogInformation("Password changed by user {UserId}; earlier sessions ended", userId);
			return CreateToken(user, impersonatorId: null, TokenLifetime);
		}

		public async Task<string> Impersonate(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default)
		{
			if (adminUserId == targetUserId)
			{
				throw new InvalidOperationException("You can't impersonate yourself.");
			}

			var target = await _context.Users.FindAsync(new object[] { targetUserId }, cancellationToken)
				?? throw new KeyNotFoundException($"User {targetUserId} was not found.");

			if (target.GetEffectiveRole() == AppRoles.Admin)
			{
				_logger.LogWarning("Refused impersonation: user {AdminId} tried to impersonate admin {TargetId}", adminUserId, targetUserId);
				throw new InvalidOperationException("An admin account can't be impersonated.");
			}

			_logger.LogWarning(
				"Impersonation audit: admin {AdminId} started impersonating user {TargetId} ({Role}) until {ExpiresAt:o}",
				adminUserId, targetUserId, target.GetEffectiveRole(), DateTime.UtcNow.Add(ImpersonationTokenLifetime));

			return CreateToken(target, adminUserId, ImpersonationTokenLifetime);
		}

		public async Task<User> AssignRole(Guid actingUserId, Guid targetUserId, string role, Guid? patientId, Guid? doctorId, CancellationToken cancellationToken = default)
		{
			if (actingUserId == targetUserId)
			{
				_logger.LogWarning("Refused role change: user {ActorId} tried to change their own role", actingUserId);
				throw new InvalidOperationException("You can't change your own role.");
			}

			if (role == AppRoles.Admin)
			{
				_logger.LogWarning("Refused role change: user {ActorId} tried to grant Admin to user {TargetId}", actingUserId, targetUserId);
				throw new InvalidOperationException("The Admin role is set from configuration and can't be granted here.");
			}

			var user = await _context.Users.FindAsync(new object[] { targetUserId }, cancellationToken)
				?? throw new KeyNotFoundException($"User {targetUserId} was not found.");

			var oldRole = user.GetEffectiveRole();
			if (oldRole == AppRoles.Admin)
			{
				_logger.LogWarning("Refused role change: user {ActorId} tried to change the role of admin {TargetId}", actingUserId, targetUserId);
				throw new InvalidOperationException("An admin's role can't be changed here.");
			}

			// Roles don't change once in use. The one step left is how the admin adds a doctor: a new login,
			// which starts as a Patient with no record, is linked to the doctor record.
			var isNewDoctorLogin = role == AppRoles.Doctor && doctorId is not null && patientId is null
				&& oldRole == AppRoles.Patient && user.PatientId is null;
			if (!isNewDoctorLogin)
			{
				_logger.LogWarning("Refused role change: user {ActorId} tried to change user {TargetId} from {OldRole} to {NewRole}", actingUserId, targetUserId, oldRole, role);
				throw new InvalidOperationException("Roles can't be changed. Only a new login can be linked to a doctor record.");
			}

			user.AssignRole(role, patientId, doctorId);
			await _context.SaveChangesAsync(cancellationToken);
			await _statusCache.InvalidateAsync(user.Id);

			_logger.LogInformation(
				"Role change: user {ActorId} changed user {TargetId} from {OldRole} to {NewRole} (patient record {PatientId}, doctor record {DoctorId})",
				actingUserId, targetUserId, oldRole, role, patientId, doctorId);

			return user;
		}

		public async Task<bool> EnsureAdmin(string name, string email, string password, CancellationToken cancellationToken = default)
		{
			var existing = await FindByEmail(email, cancellationToken);
			if (existing is not null)
			{
				if (existing.GetEffectiveRole() != AppRoles.Admin)
				{
					// Never promote an existing account: anyone could have registered with this email first.
					_logger.LogWarning("Admin bootstrap skipped: {Email} already belongs to a non-admin account", email);
				}
				return false;
			}

			var admin = new User(name, email, AppRoles.Admin);
			_passwords.SetPassword(admin, password);
			_context.Users.Add(admin);
			await _context.SaveChangesAsync(cancellationToken);

			_logger.LogInformation("Admin bootstrap created admin account {UserId}", admin.Id);
			return true;
		}

		public async Task<User> Disable(Guid actingUserId, Guid targetUserId, CancellationToken cancellationToken = default)
		{
			var user = await FindForAdminChange(actingUserId, targetUserId, "disable", cancellationToken);
			user.Disable(DateTime.UtcNow);
			await _context.SaveChangesAsync(cancellationToken);
			await _statusCache.InvalidateAsync(user.Id);

			_logger.LogWarning("Account disabled: user {ActorId} disabled user {TargetId} ({Role}) at {DisabledAt:o}",
				actingUserId, targetUserId, user.GetEffectiveRole(), user.DisabledAt);
			return user;
		}

		public async Task<User> Enable(Guid actingUserId, Guid targetUserId, CancellationToken cancellationToken = default)
		{
			var user = await FindForAdminChange(actingUserId, targetUserId, "enable", cancellationToken);
			user.Enable();
			await _context.SaveChangesAsync(cancellationToken);
			await _statusCache.InvalidateAsync(user.Id);

			_logger.LogWarning("Account enabled: user {ActorId} re-enabled user {TargetId} ({Role})",
				actingUserId, targetUserId, user.GetEffectiveRole());
			return user;
		}

		public async Task<IReadOnlyList<User>> GetUsersDisabledBefore(DateTime cutoffUtc, CancellationToken cancellationToken = default)
		{
			return await _context.Users
				.Where(u => u.DisabledAt != null && u.DisabledAt <= cutoffUtc)
				.ToListAsync(cancellationToken);
		}

		public async Task<IReadOnlySet<Guid>> GetDisabledDoctorIds(CancellationToken cancellationToken = default)
		{
			var disabledDoctors = await _context.Users
				.Where(u => u.DisabledAt != null && u.DoctorId != null)
				.ToListAsync(cancellationToken);
			return disabledDoctors.Select(u => u.DoctorId!.Value).ToHashSet();
		}

		private async Task<User> FindForAdminChange(Guid actingUserId, Guid targetUserId, string action, CancellationToken cancellationToken)
		{
			if (actingUserId == targetUserId)
			{
				throw new InvalidOperationException($"You can't {action} your own account.");
			}

			var user = await _context.Users.FindAsync(new object[] { targetUserId }, cancellationToken)
				?? throw new KeyNotFoundException($"User {targetUserId} was not found.");

			if (user.GetEffectiveRole() == AppRoles.Admin)
			{
				throw new InvalidOperationException($"You can't {action} an admin account.");
			}

			return user;
		}

		public async Task RemoveUser(Guid Id, CancellationToken cancellationToken = default)
		{
			var user = await _context.Users.FindAsync(new object[] { Id }, cancellationToken);
			if (user is not null)
			{
				if (user.GetEffectiveRole() == AppRoles.Admin)
				{
					throw new InvalidOperationException("An admin account can't be removed.");
				}

				_context.Users.Remove(user);
				await _context.SaveChangesAsync(cancellationToken);
				await _statusCache.InvalidateAsync(Id);
			}
			else
			{
				throw new ArgumentNullException(nameof(Id), "UserId not Found");
			}
		}

		private Task<User?> FindByEmail(string email, CancellationToken cancellationToken) => _context.FindUserByEmailAsync(email, cancellationToken);

		// The one place token claims are decided; the frontend reads "role", "PatientId" and "DoctorId".
		private string CreateToken(User user, Guid? impersonatorId, TimeSpan lifetime)
		{
			var claims = new List<Claim>
			{
				new(JwtRegisteredClaimNames.Sub, _configuration["Jwt:Subject"] ?? throw new InvalidOperationException("Jwt:Subject is missing")),
				new(AppClaims.UserId, user.Id.ToString()),
				new(AppClaims.UserName, user.Name),
				new(AppClaims.Role, user.GetEffectiveRole()),
				new(AppClaims.SessionVersion, user.GetSessionVersion().ToString(CultureInfo.InvariantCulture)),
			};

			if (user.PatientId is Guid patientId)
			{
				claims.Add(new Claim(AppClaims.PatientId, patientId.ToString()));
			}

			if (user.DoctorId is Guid doctorId)
			{
				claims.Add(new Claim(AppClaims.DoctorId, doctorId.ToString()));
			}

			if (impersonatorId is Guid adminId)
			{
				claims.Add(new Claim(AppClaims.ImpersonatorId, adminId.ToString()));
			}

			var signIn = new SigningCredentials(JwtSigningKey.Load(_configuration), SecurityAlgorithms.HmacSha256);

			var token = new JwtSecurityToken(
				_configuration["Jwt:Issuer"],
				_configuration["Jwt:Audience"],
				claims,
				expires: DateTime.UtcNow.Add(lifetime),
				signingCredentials: signIn);

			return new JwtSecurityTokenHandler().WriteToken(token);
		}
	}
}
