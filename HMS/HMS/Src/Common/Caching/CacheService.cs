using Microsoft.AspNetCore.Http.HttpResults;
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

        public async Task SetCacheDataAsync<T>(string key, T value)
        {
            var options = new DistributedCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromHours(1)); // Set expiration time

            var jsonData = JsonSerializer.Serialize(value);
            await _cache.SetStringAsync(key, jsonData, options);
        }

        public async Task<T> GetCacheDataAsync<T>(string key)
        {
            var jsonData = await _cache.GetStringAsync(key);
            return jsonData == null ? throw new ArgumentNullException("key","cache does not exist"): JsonSerializer.Deserialize<T>(jsonData);
        }

        public bool RemoveData(string key)
        {
            _cache.Remove(key);
            return true;
        }
    }
}