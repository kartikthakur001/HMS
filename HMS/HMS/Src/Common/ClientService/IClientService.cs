namespace Common.ClientService
{
    public interface IClientService
    {
        Task<TResponse?> GetAsync<TResponse>(string serviceType, string url, CancellationToken cancellationToken = default);

        Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceType, string url, TRequest request, CancellationToken cancellationToken = default);

        public Task<TResponse?> LongPollAsync<TResponse>(string serviceType, string url, TimeSpan pollingInterval, TimeSpan timeout, CancellationToken cancellationToken = default) where TResponse : class;
    }
}