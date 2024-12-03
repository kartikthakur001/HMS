using System.Net;
using DoctorClient.ApiServiceSetting;

namespace DoctorClient.Interfaces
{
    public record ApiService : IApiService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly IHttpContextAccessor _context;

        public ApiService(IHttpClientFactory clientFactory, IHttpContextAccessor context)
        {
            _clientFactory = clientFactory;
            _context = context;
        }

        public async Task<TResponse?> GetAsync<TResponse>(string serviceType, string url, CancellationToken cancellationToken = default)
        {
            var client = GetHttpClient(serviceType, cancellationToken);
            var response = await client.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return default;
            }
            return await ReadContentAsync<TResponse>(response, cancellationToken);
        }

        public async Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceType, string url, TRequest request, CancellationToken cancellationToken = default)
        {
            var client = GetHttpClient(serviceType, cancellationToken);
            var response = await client.PutAsJsonAsync(url, request, cancellationToken);
            return await ReadContentAsync<TResponse>(response, cancellationToken);
        }

        private static async Task<T?> ReadContentAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (typeof(T) == typeof(string))
            {
                return (T)(object)await response.Content.ReadAsStringAsync(cancellationToken);
            }
            else
            {
                return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            }
        }

        private HttpClient GetHttpClient(string serviceType, CancellationToken cancellationToken)
        {
            var client = _clientFactory.CreateClient(serviceType);
            client.DefaultRequestVersion = HttpVersion.Version20;
            client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
            client.DefaultRequestHeaders.Authorization = _context?.HttpContext?.GetAuthenticationHeaderValue();

            return client;
        }
    }
}