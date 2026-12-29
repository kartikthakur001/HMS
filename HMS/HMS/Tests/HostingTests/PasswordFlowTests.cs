using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Channels;
using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Invites;
using AuthenticationMicroservice.Passwords;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Hms.AuthenticationHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace HostingTests
{
	/// <summary>
	/// The password flows over HTTP, through the real pipeline, token checks and background sender. Only the database,
	/// cache and mail provider are replaced.
	/// </summary>
	public sealed class PasswordFlowTests : IDisposable
	{
		private const string Email = "asha@test.com";
		private const string AdminEmail = "admin@test.com";
		private const string OldPassword = "correct horse battery";
		private const string NewPassword = "a brand new password";

		private readonly CapturingSender _sender = new();
		private readonly WebApplicationFactory<AuthenticationHostMarker> _factory;

		public PasswordFlowTests()
		{
			var database = Guid.NewGuid().ToString();
			_factory = new WebApplicationFactory<AuthenticationHostMarker>().WithWebHostBuilder(builder =>
			{
				builder.UseEnvironment(Environments.Development);
				builder.UseSetting("Invites:FrontendUrl", "https://hms.example");
				builder.ConfigureTestServices(services =>
				{
					foreach (var descriptor in services.Where(NeedsRealInfrastructure).ToList())
					{
						services.Remove(descriptor);
					}

					services.AddDbContext<CosmosDbContext>(options => options.UseInMemoryDatabase(database));
					services.RemoveAll<IDistributedCache>();
					services.AddDistributedMemoryCache();
					services.RemoveAll<IEmailSender>();
					services.AddSingleton<IEmailSender>(_sender);
				});
			});
		}

		public void Dispose() => _factory.Dispose();

		[Fact]
		public async Task ForgottenPassword_IsReset_AndTheOldPasswordAndSessionsStopWorking()
		{
			using var client = await StartWithUsers();
			var oldSession = await SignIn(client, Email, OldPassword);

			Assert.Equal(HttpStatusCode.Accepted, (await Post(client, "ForgotPasswordAsync", new { email = Email })).StatusCode);
			var token = await _sender.NextTokenAsync();
			// Asking for a link changes nothing yet: the session is refused as "not an admin", not as signed out.
			Assert.Equal(HttpStatusCode.Forbidden, await ProbeSession(client, oldSession));

			Assert.Equal(HttpStatusCode.NoContent, (await Post(client, "ResetPasswordAsync", new { token, password = NewPassword })).StatusCode);

			Assert.Equal(HttpStatusCode.Unauthorized, await ProbeSession(client, oldSession));
			Assert.Equal(HttpStatusCode.Unauthorized, (await Post(client, "ValidateUserAsync", new { email = Email, password = OldPassword })).StatusCode);
			Assert.Equal(HttpStatusCode.Forbidden, await ProbeSession(client, await SignIn(client, Email, NewPassword)));
			Assert.Equal(HttpStatusCode.BadRequest, (await Post(client, "ResetPasswordAsync", new { token, password = OldPassword })).StatusCode);
		}

		[Fact]
		public async Task ForgotPassword_AnswersTheSame_ForAnyEmail()
		{
			using var client = await StartWithUsers();

			var known = await Describe(await Post(client, "ForgotPasswordAsync", new { email = Email }));

			Assert.Equal(known, await Describe(await Post(client, "ForgotPasswordAsync", new { email = "nobody@test.com" })));
			Assert.Equal(known, await Describe(await Post(client, "ForgotPasswordAsync", new { email = AdminEmail })));
		}

		[Fact]
		public async Task ForgotPassword_DoesNotWaitForTheEmail()
		{
			using var client = await StartWithUsers();
			_sender.Hold = new TaskCompletionSource();

			var response = await Post(client, "ForgotPasswordAsync", new { email = Email }).WaitAsync(TimeSpan.FromSeconds(10));

			Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
			_sender.Hold.SetResult();
		}

		[Fact]
		public async Task ForgotPassword_IsLimitedPerEmail_WithRetryAfter()
		{
			using var client = await StartWithUsers();
			for (var i = 0; i < PasswordThrottle.ResetRequestsPerEmail; i++)
			{
				await Post(client, "ForgotPasswordAsync", new { email = "nobody@test.com" });
			}

			var refused = await Post(client, "ForgotPasswordAsync", new { email = "nobody@test.com" });

			Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
			Assert.NotNull(refused.Headers.RetryAfter);
		}

		[Fact]
		public async Task ForgotPassword_SaysSo_WhenEmailIsNotSetUp()
		{
			using var client = await StartWithUsers();
			_sender.IsConfigured = false;

			Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Post(client, "ForgotPasswordAsync", new { email = Email })).StatusCode);
		}

		[Fact]
		public async Task ChangedPassword_KeepsThisSession_AndEndsTheOthers()
		{
			using var client = await StartWithUsers();
			var phone = await SignIn(client, Email, OldPassword);
			var laptop = await SignIn(client, Email, OldPassword);

			var wrong = await Post(client, "ChangePasswordAsync", new { currentPassword = "not my password", newPassword = NewPassword }, laptop);
			Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
			Assert.Equal(HttpStatusCode.Forbidden, await ProbeSession(client, phone));

			var changed = await Post(client, "ChangePasswordAsync", new { currentPassword = OldPassword, newPassword = NewPassword }, laptop);
			Assert.Equal(HttpStatusCode.OK, changed.StatusCode);

			Assert.Equal(HttpStatusCode.Unauthorized, await ProbeSession(client, phone));
			Assert.Equal(HttpStatusCode.Unauthorized, await ProbeSession(client, laptop));
			Assert.Equal(HttpStatusCode.Forbidden, await ProbeSession(client, await ReadToken(changed)));
			await SignIn(client, Email, NewPassword);
		}

		[Fact]
		public async Task ChangePassword_VoidsAnOutstandingResetLink()
		{
			using var client = await StartWithUsers();
			await Post(client, "ForgotPasswordAsync", new { email = Email });
			var token = await _sender.NextTokenAsync();

			await Post(client, "ChangePasswordAsync", new { currentPassword = OldPassword, newPassword = NewPassword }, await SignIn(client, Email, OldPassword));

			Assert.Equal(HttpStatusCode.BadRequest, (await Post(client, "ResetPasswordAsync", new { token, password = "someone else's" })).StatusCode);
		}

		[Fact]
		public async Task ChangePassword_IsClosedToTheAdmin_EvenWhileImpersonating()
		{
			using var client = await StartWithUsers();
			var admin = await SignIn(client, AdminEmail, OldPassword);
			var body = new { currentPassword = OldPassword, newPassword = NewPassword };
			Guid userId;
			using (var scope = _factory.Services.CreateScope())
			{
				userId = (await scope.ServiceProvider.GetRequiredService<CosmosDbContext>().Users.SingleAsync(u => u.Email == Email)).Id;
			}

			var impersonating = await ReadToken(await Post(client, $"{userId}/ImpersonateAsync", new { }, admin));

			Assert.Equal(HttpStatusCode.Forbidden, (await Post(client, "ChangePasswordAsync", body, admin)).StatusCode);
			Assert.Equal(HttpStatusCode.Forbidden, (await Post(client, "ChangePasswordAsync", body, impersonating)).StatusCode);
			Assert.Equal(HttpStatusCode.Unauthorized, (await Post(client, "ChangePasswordAsync", body)).StatusCode);
		}

		// Startup work that would call Cosmos DB, and the Cosmos registration itself. The reset worker stays.
		private static bool NeedsRealInfrastructure(ServiceDescriptor descriptor)
		{
			if (descriptor.ServiceType == typeof(IHostedService))
			{
				return descriptor.ImplementationType?.Namespace == "Hms.Hosting";
			}

			return descriptor.ServiceType == typeof(CosmosDbContext)
				|| (descriptor.ServiceType.IsGenericType && descriptor.ServiceType.GenericTypeArguments.Contains(typeof(CosmosDbContext)));
		}

		private async Task<HttpClient> StartWithUsers()
		{
			var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
			using var scope = _factory.Services.CreateScope();
			var db = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
			var passwords = scope.ServiceProvider.GetRequiredService<UserPasswordService>();
			foreach (var (email, role) in new[] { (Email, AppRoles.Patient), (AdminEmail, AppRoles.Admin) })
			{
				var user = new User("Asha", email, role);
				passwords.SetPassword(user, OldPassword);
				db.Users.Add(user);
			}

			await db.SaveChangesAsync();
			return client;
		}

		private static async Task<string> SignIn(HttpClient client, string email, string password)
		{
			var response = await Post(client, "ValidateUserAsync", new { email, password });
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			return await ReadToken(response);
		}

		/// <summary>401 for a session that has ended, 403 for a live patient session: the endpoint is for the admin.</summary>
		private static async Task<HttpStatusCode> ProbeSession(HttpClient client, string token)
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, "/Auth/UsersAsync");
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
			return (await client.SendAsync(request)).StatusCode;
		}

		private static async Task<HttpResponseMessage> Post(HttpClient client, string action, object body, string? token = null)
		{
			using var request = new HttpRequestMessage(HttpMethod.Post, $"/Auth/{action}") { Content = JsonContent.Create(body) };
			if (token is not null)
			{
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
			}

			return await client.SendAsync(request);
		}

		private static async Task<string> ReadToken(HttpResponseMessage response) => (await response.Content.ReadAsStringAsync()).Trim('"');

		private static async Task<string> Describe(HttpResponseMessage response) =>
			$"{response.StatusCode} {response.Headers} {response.Content.Headers} {await response.Content.ReadAsStringAsync()}";

		private sealed class CapturingSender : IEmailSender
		{
			private readonly Channel<EmailMessage> _sent = Channel.CreateUnbounded<EmailMessage>();

			public bool IsConfigured { get; set; } = true;

			/// <summary>When set, sending waits for it, like a stalled mail server.</summary>
			public TaskCompletionSource? Hold { get; set; }

			public async Task<bool> TrySendAsync(EmailMessage message, CancellationToken cancellationToken)
			{
				if (Hold is not null)
				{
					await Hold.Task.WaitAsync(cancellationToken);
				}

				return _sent.Writer.TryWrite(message);
			}

			public async Task<string> NextTokenAsync()
			{
				var message = await _sent.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
				return message.TextBody.Split("/reset-password#token=")[1].Split('\n')[0].Trim();
			}
		}
	}
}
