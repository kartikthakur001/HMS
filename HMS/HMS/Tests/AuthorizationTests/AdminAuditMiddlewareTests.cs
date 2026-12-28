using Common.Auditing;
using Common.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace AuthorizationTests
{
	public class AdminAuditMiddlewareTests
	{
		private readonly Mock<ILogger<AdminAuditMiddleware>> _logger = new();

		[Fact]
		public async Task ImpersonatedWrite_IsLoggedAndAllowedByDefault()
		{
			var (middleware, nextCalled) = Build(allowWrites: null);
			var context = Request("POST", TestPrincipals.Build(AppRoles.Doctor, doctorId: Guid.NewGuid(), impersonatorId: Guid.NewGuid()));

			await middleware.InvokeAsync(context);

			Assert.True(nextCalled());
			VerifyLogged(LogLevel.Warning, Times.Once());
		}

		[Fact]
		public async Task ImpersonatedWrite_IsRefusedWhenWritesAreOff()
		{
			var (middleware, nextCalled) = Build(allowWrites: "false");
			var context = Request("PUT", TestPrincipals.Build(AppRoles.Patient, patientId: Guid.NewGuid(), impersonatorId: Guid.NewGuid()));

			await middleware.InvokeAsync(context);

			Assert.False(nextCalled());
			Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
		}

		[Fact]
		public async Task ImpersonatedRead_IsNeitherLoggedNorBlocked()
		{
			var (middleware, nextCalled) = Build(allowWrites: "false");

			await middleware.InvokeAsync(Request("GET", TestPrincipals.Build(AppRoles.Doctor, impersonatorId: Guid.NewGuid())));

			Assert.True(nextCalled());
			VerifyLogged(LogLevel.Warning, Times.Never());
		}

		[Fact]
		public async Task AdminWrite_IsLogged_PatientWriteIsNot()
		{
			var (middleware, _) = Build(allowWrites: null);

			await middleware.InvokeAsync(Request("POST", TestPrincipals.Admin()));
			VerifyLogged(LogLevel.Warning, Times.Once());

			await middleware.InvokeAsync(Request("POST", TestPrincipals.Patient(Guid.NewGuid())));
			VerifyLogged(LogLevel.Warning, Times.Once());
		}

		[Fact]
		public async Task AdminAndImpersonatedWrites_AreStored_AndAStoreFailureDoesNotBreakTheRequest()
		{
			var store = new Mock<IAuditLog>();
			store.Setup(s => s.RecordAsync(It.IsAny<AuditRecord>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("down"));
			var services = new Mock<IServiceProvider>();
			services.Setup(s => s.GetService(typeof(IAuditLog))).Returns(store.Object);
			var (middleware, nextCalled) = Build(allowWrites: null);
			var context = Request("PUT", TestPrincipals.Admin());
			context.RequestServices = services.Object;

			await middleware.InvokeAsync(context);

			Assert.True(nextCalled());
			store.Verify(s => s.RecordAsync(It.Is<AuditRecord>(r => r.Method == "PUT" && r.Path == "/test"), It.IsAny<CancellationToken>()), Times.Once);
		}

		private (AdminAuditMiddleware, Func<bool>) Build(string? allowWrites)
		{
			var called = false;
			var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				[AdminAuditMiddleware.AllowImpersonatedWritesKey] = allowWrites,
			}).Build();
			var middleware = new AdminAuditMiddleware(_ => { called = true; return Task.CompletedTask; }, _logger.Object, config);
			return (middleware, () => called);
		}

		private static DefaultHttpContext Request(string method, System.Security.Claims.ClaimsPrincipal user)
		{
			var context = new DefaultHttpContext { User = user };
			context.Request.Method = method;
			context.Request.Path = "/test";
			return context;
		}

		private void VerifyLogged(LogLevel level, Times times) =>
			_logger.Verify(l => l.Log(level, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);
	}
}
