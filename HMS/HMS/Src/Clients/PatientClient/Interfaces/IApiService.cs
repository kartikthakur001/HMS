namespace PatientClient.Interfaces
{
    public interface IApiService
    {
        Task<TResponse?> GetAsync<TResponse>(string serviceType, string url, CancellationToken cancellationToken = default);

        Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceType, string url, TRequest request, CancellationToken cancellationToken = default);
    }
}