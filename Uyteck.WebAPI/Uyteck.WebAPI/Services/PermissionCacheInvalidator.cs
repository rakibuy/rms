using Microsoft.Extensions.Caching.Memory;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;

namespace Uyteck.WebAPI.Services;

/// <summary>
/// IMemoryCache-backed implementation of <see cref="IPermissionCacheInvalidator"/>.
/// Lives in the WebAPI assembly so it can reuse the same cache keys as the
/// authorization filters (<see cref="PermissionCacheKeys"/>), keeping the reader
/// (filters) and writer (this invalidator) in sync.
/// Singleton — IMemoryCache is singleton-safe.
/// </summary>
public sealed class PermissionCacheInvalidator : IPermissionCacheInvalidator
{
    private readonly IMemoryCache _cache;

    public PermissionCacheInvalidator(IMemoryCache cache) => _cache = cache;

    public void InvalidateUser(int userId)
        => PermissionCacheKeys.InvalidateUser(_cache, userId);

    public void InvalidateUsers(IEnumerable<int> userIds)
    {
        foreach (var id in userIds.Distinct())
            PermissionCacheKeys.InvalidateUser(_cache, id);
    }
}
