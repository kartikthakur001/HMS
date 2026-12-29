using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Common.ClientService
{
    /// Represents a service for making HTTP requests to various clients.
    public record ClientService : IClientService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly IHttpContextAccessor _context;
        /// <summary>
        /// Initializes a new instance of the ClientService class.
        /// </summary>
        public ClientService(IHttpClientFactory clientFactory, IHttpContextAccessor context)
        {
            _clientFactory = clientFactory;
            _context = context;
        }
        /// <summary>
        /// Sends a GET request to the specified URL and returns the response as an object of type TResponse.
        /// </summary>
        public async Task<TResponse?> GetAsync<TResponse>(string serviceType, string url, CancellationToken cancellationToken = default)
        {
            var client = GetHttpClient(serviceType);
            var response = await client.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return default;
            }
            // An error answer is JSON too: unchecked, it would be read as a TResponse with every field empty.
            response.EnsureSuccessStatusCode();
            return await ReadContentAsync<TResponse>(response, cancellationToken);
        }
        /// <summary>
        /// Sends a PUT request with the specified request object to the specified URL and returns the response as an object of type TResponse.
        /// </summary>
        public async Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceType, string url, TRequest request, CancellationToken cancellationToken = default)
        {
            var client = GetHttpClient(serviceType);
            var response = await client.PutAsJsonAsync(url, request, cancellationToken);
            // An error answer is JSON too: unchecked, it would be read as a TResponse with every field empty.
            response.EnsureSuccessStatusCode();
            return await ReadContentAsync<TResponse>(response, cancellationToken);
        }
        /// <summary>
        /// Reads the content of the HTTP response message and deserializes it to an object of type T
        /// </summary>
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
        /// <summary>
        /// Creates and configures an HTTP client for the specified service type.
        /// </summary>
        private HttpClient GetHttpClient(string serviceType)
        {
            var client = _clientFactory.CreateClient(serviceType);
            client.DefaultRequestVersion = HttpVersion.Version20;
            client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
            client.DefaultRequestHeaders.Authorization = _context?.HttpContext?.GetAuthenticationHeaderValue();

            return client;
        }

         /// <summary>
        /// Performs long polling by repeatedly calling the GetAsync method until a valid response is received or a timeout occurs.
        /// </summary>
        public async Task<TResponse?> LongPollAsync<TResponse>(string serviceType, string url, TimeSpan pollingInterval, TimeSpan timeout, CancellationToken cancellationToken = default) where TResponse : class
        {
            var startTime = DateTime.UtcNow;
            while (DateTime.UtcNow - startTime < timeout)
            {
                var response = await GetAsync<TResponse>(serviceType, url, cancellationToken);
                if (response is not null)
                {
                    return response;
                }
                await Task.Delay(pollingInterval, cancellationToken);
            }
            return default;
        }
    }
}