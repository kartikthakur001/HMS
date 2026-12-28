namespace Common.Caching
{
    public interface ICacheService
    {
        Task SetCacheDataAsync<T>(string key, T value, CancellationToken cancellationToken = default);
        Task<T?> GetCacheDataAsync<T>(string key, CancellationToken cancellationToken = default);
        bool ClearCache(string service, Guid Id);
    }
}