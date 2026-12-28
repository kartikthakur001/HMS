using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Controllers;
using AuthenticationMicroservice.Repository;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AuthorizationTests
{
	public class LoginEndpointTests
	{
		[Theory]
		[InlineData("unknown email")]
		[InlineData("wrong password")]
		[InlineData("account disabled")]
		public async Task RefusedSignIn_Returns401_WithTheSameGenericMessage(string reason)
		{
			var controller = ControllerThatThrows(new InvalidCredentialsException(reason));

			var result = await controller.ValidateUserAsync(new ValidateUserCommand());

			var problem = Assert.IsAssignableFrom<ObjectResult>(result.Result);
			Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
			var details = Assert.IsType<ProblemDetails>(problem.Value);
			Assert.Equal(InvalidCredentialsException.PublicMessage, details.Title);
			Assert.DoesNotContain(reason, details.Title + details.Detail);
		}

		[Fact]
		public async Task ServerFault_IsNotMaskedAsUnauthorized()
		{
			var controller = ControllerThatThrows(new InvalidOperationException("Cosmos DB unavailable"));

			// Propagates to the host, which answers 500.
			await Assert.ThrowsAsync<InvalidOperationException>(() => controller.ValidateUserAsync(new ValidateUserCommand()));
		}

		[Fact]
		public async Task GoodSignIn_ReturnsTheToken()
		{
			var mediator = new Mock<IMediator>();
			mediator.Setup(m => m.Send(It.IsAny<ValidateUserCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync("jwt");
			var controller = Controller(mediator.Object);

			var result = await controller.ValidateUserAsync(new ValidateUserCommand());

			Assert.Equal("jwt", result.Value);
		}

		private static AuthController ControllerThatThrows(Exception ex)
		{
			var mediator = new Mock<IMediator>();
			mediator.Setup(m => m.Send(It.IsAny<ValidateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(ex);
			return Controller(mediator.Object);
		}

		[Fact]
		public async Task TooManyAttempts_Returns429_WithoutCheckingThePassword()
		{
			var mediator = new Mock<IMediator>();
			mediator.Setup(m => m.Send(It.IsAny<ValidateUserCommand>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(new InvalidCredentialsException("wrong password"));
			var controller = Controller(mediator.Object);
			var command = new ValidateUserCommand { Email = "asha@test.com", Password = "guess-guess" };

			for (var attempt = 0; attempt < LoginThrottle.AttemptsPerAccountAndIp; attempt++)
			{
				await controller.ValidateUserAsync(command);
			}
			var result = await controller.ValidateUserAsync(command);

			Assert.Equal(StatusCodes.Status429TooManyRequests, Assert.IsType<ObjectResult>(result.Result).StatusCode);
			Assert.NotEmpty(controller.Response.Headers.RetryAfter.ToString());
			mediator.Verify(
				m => m.Send(It.IsAny<ValidateUserCommand>(), It.IsAny<CancellationToken>()),
				Times.Exactly(LoginThrottle.AttemptsPerAccountAndIp));
		}

		private static AuthController Controller(IMediator mediator) =>
			new(mediator, new LoginThrottle(), NullLogger<AuthController>.Instance)
			{
				ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
			};
	}
}
