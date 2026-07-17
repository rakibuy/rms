using Uyteck.Application.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class CacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<CacheService> _logger;

    public CacheService(IMemoryCache cache, ILogger<CacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public T? Get<T>(string key)
    {
        if (_cache.TryGetValue(key, out T? value))
        {
            _logger.LogDebug("Cache HIT for key: {Key}", key);
            return value;
        }

        _logger.LogDebug("Cache MISS for key: {Key}", key);
        return default;
    }

    public void Set<T>(string key, T value, TimeSpan? expiration = null)
    {
        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(30),
            SlidingExpiration = TimeSpan.FromMinutes(10)
        };

        _cache.Set(key, value, cacheOptions);
        _logger.LogDebug("Cache SET for key: {Key}", key);
    }

    public void Remove(string key)
    {
        _cache.Remove(key);
        _logger.LogDebug("Cache REMOVED for key: {Key}", key);
    }

    public bool Exists(string key)
    {
        return _cache.TryGetValue(key, out _);
    }

    public void Clear()
    {
        if (_cache is MemoryCache memCache)
        {
            memCache.Compact(1.0);
            _logger.LogInformation("Cache cleared");
        }
    }
}