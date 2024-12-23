namespace Common.Caching
{
    public interface ICacheService
    {
        Task SetCacheDataAsync<T>(string key, T value);
        Task<T?> GetCacheDataAsync<T>(string key);
        bool ClearCache(string service, Guid Id);
    }
}