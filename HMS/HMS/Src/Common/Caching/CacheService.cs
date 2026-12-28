using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace Common.Caching
{
    public class CacheService : ICacheService
    {
        private readonly IDistributedCache _cache;

        public CacheService(IDistributedCache cache)
        {
            _cache = cache;
        }

        public async Task SetCacheDataAsync<T>(string key, T value, CancellationToken cancellationToken = default)
        {
            var options = new DistributedCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromHours(1)); // Set expiration time

            var jsonData = JsonSerializer.Serialize(value);
            await _cache.SetStringAsync(key, jsonData, options, cancellationToken).ConfigureAwait(false);
        }

        public async Task<T?> GetCacheDataAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            var jsonData = await _cache.GetStringAsync(key, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrEmpty(jsonData))
            {
                return default;
            }
            return JsonSerializer.Deserialize<T>(jsonData);
        }

        public bool ClearCache(string service, Guid Id)
        {
            var cacheKey1 = $"{service}:{Id}";
            var cacheKey2 = $"{service}s";
            _cache.Remove(cacheKey1);
            _cache.Remove(cacheKey2);
            return true;
        }
    }
}