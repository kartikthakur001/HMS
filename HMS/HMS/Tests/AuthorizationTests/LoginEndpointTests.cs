using AuthenticationMicroservice.Commands;
using AuthenticationMicroservice.Controllers;
using AuthenticationMicroservice.Repository;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
			var controller = new AuthController(mediator.Object);

			var result = await controller.ValidateUserAsync(new ValidateUserCommand());

			Assert.Equal("jwt", result.Value);
		}

		private static AuthController ControllerThatThrows(Exception ex)
		{
			var mediator = new Mock<IMediator>();
			mediator.Setup(m => m.Send(It.IsAny<ValidateUserCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(ex);
			return new AuthController(mediator.Object) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
		}
	}
}
