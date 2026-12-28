using AuthenticationMicroservice.Repository;

namespace Hms.Hosting
{
	/// <summary>
	/// Creates the single admin account at startup from configuration (user secrets locally,
	/// environment variables elsewhere). Nothing is hardcoded:
	///   Admin:Email      required to enable the bootstrap
	///   Admin:Password   required, 12 to 128 characters
	///   Admin:Name       optional, defaults to "Admin"
	/// If neither Email nor Password is set the bootstrap is skipped. If only one is set, startup fails,
	/// because that is almost certainly a typo. An existing account with the same email is never changed.
	/// </summary>
	public class AdminSeedService : IHostedService
	{
		private const int MinPasswordLength = 12;
		private const int MaxPasswordLength = 128;

		private readonly IServiceProvider _serviceProvider;
		private readonly IConfiguration _configuration;
		private readonly ILogger<AdminSeedService> _logger;

		public AdminSeedService(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<AdminSeedService> logger)
		{
			_serviceProvider = serviceProvider;
			_configuration = configuration;
			_logger = logger;
		}

		public async Task StartAsync(CancellationToken cancellationToken)
		{
			var email = _configuration["Admin:Email"];
			var password = _configuration["Admin:Password"];
			var name = _configuration["Admin:Name"] ?? "Admin";

			if (string.IsNullOrWhiteSpace(email) && string.IsNullOrEmpty(password))
			{
				_logger.LogInformation("Admin bootstrap skipped: Admin:Email and Admin:Password are not set");
				return;
			}

			if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
			{
				throw new InvalidOperationException("Admin bootstrap needs both Admin:Email and Admin:Password, or neither.");
			}

			if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
			{
				throw new InvalidOperationException($"Admin:Password must be {MinPasswordLength} to {MaxPasswordLength} characters.");
			}

			using var scope = _serviceProvider.CreateScope();
			var auth = scope.ServiceProvider.GetRequiredService<IAuth>();
			await auth.EnsureAdmin(name, email, password, cancellationToken);
		}

		public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
	}
}
