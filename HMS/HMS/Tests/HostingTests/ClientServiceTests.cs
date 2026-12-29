using System.Net;
using System.Text;
using Common.ClientService;
using Microsoft.AspNetCore.Http;
using PatientClient.DTOs;

namespace HostingTests
{
	public class ClientServiceTests
	{
		[Fact]
		public async Task AnErrorAnswerWithAJsonBody_IsAFailure_NotAnEmptyRecord()
		{
			var service = new ClientService(new StubFactory(), new HttpContextAccessor());

			var error = await Assert.ThrowsAsync<HttpRequestException>(() => service.GetAsync<PatientDto>("PatientMicroservice", "any"));

			Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
		}

		private sealed class StubFactory : IHttpClientFactory
		{
			public HttpClient CreateClient(string name) => new(new ProblemHandler()) { BaseAddress = new Uri("https://localhost") };
		}

		private sealed class ProblemHandler : HttpMessageHandler
		{
			protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
				Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
				{
					Content = new StringContent("""{"title":"Something went wrong on our side."}""", Encoding.UTF8, "application/problem+json"),
				});
		}
	}
}
