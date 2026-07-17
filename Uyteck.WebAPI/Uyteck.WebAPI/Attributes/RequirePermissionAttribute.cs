using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using Uyteck.Core.Interfaces;

namespace Uyteck.WebAPI.Attributes;

// ════════════════════════════════════════════════════════════════════════════
// Shared cache helpers
// ════════════════════════════════════════════════════════════════════════════

internal static class PermissionCacheKeys
{
    internal const int TtlMinutes = 15;

    internal static string UrlPerms(int userId)  => $"user_url_perms_{userId}";
    internal static string MenuPerms(int userId) => $"user_menu_perms_{userId}";

    /// <summary>
    /// Call after any role-permission or user-role change so that the next request
    /// for the affected user fetches fresh data from the DB.
    /// </summary>
    internal static void InvalidateUser(IMemoryCache cache, int userId)
    {
        cache.Remove(UrlPerms(userId));
        cache.Remove(MenuPerms(userId));
    }
}

// ════════════════════════════════════════════════════════════════════════════
// 1. RequirePermission — flat JWT claim check (primary guard)
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Allows access if the user has the given permission on <b>any</b> menu.
/// Reads flat claims ("READ", "CREATE" …) directly from the JWT.
/// menuPermissions are NOT stored in the JWT — they live in the response body /
/// localStorage to keep the token small.
/// Usage: [RequirePermission(PermissionType.UPDATE)]
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class RequirePermissionAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _required;

    public RequirePermissionAttribute(params PermissionType[] permissions)
        => _required = permissions.Select(p => p.ToString()).ToArray();

    public RequirePermissionAttribute(params string[] permissions)
        => _required = permissions;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (!user.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var claims = user.Claims
            .Where(c => c.Type == "permission")
            .Select(c => c.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!_required.Any(p => claims.Contains(p)))
            context.Result = new ForbidResult();
    }
}

// ════════════════════════════════════════════════════════════════════════════
// 2. RequireMenuUrlPermission — URL-scoped DB/cache check  ← PREFERRED
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Allows access only if the user has the specified permission on the given
/// <paramref name="menuUrl"/>.
/// <para>
/// Lookup order: IMemoryCache (15 min) → DB (GetUserMenuPermissionsAsync).
/// </para>
/// <para>
/// Cache is automatically invalidated when role-permissions or user-roles change
/// via <see cref="PermissionCacheKeys.InvalidateUser"/>.
/// </para>
/// Usage: [RequireMenuUrlPermission("/users", PermissionType.READ)]
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class RequireMenuUrlPermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string   _menuUrl;
    private readonly string[] _required;

    public RequireMenuUrlPermissionAttribute(string menuUrl, params PermissionType[] permissions)
    {
        _menuUrl  = menuUrl;
        _required = permissions.Select(p => p.ToString()).ToArray();
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var principal = context.HttpContext.User;
        if (!principal.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var userIdClaim = principal.FindFirst("userId")?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var urlPerms = await GetUrlPermissionsAsync(context.HttpContext, userId);

        var hasAccess = _required.Any(req =>
        {
            if (urlPerms.TryGetValue(_menuUrl, out var exact) && exact.Contains(req))
                return true;

            // parent prefix match: "/users" covers "/users/profile"
            foreach (var (url, perms) in urlPerms)
            {
                if (_menuUrl.StartsWith(url + "/", StringComparison.OrdinalIgnoreCase)
                    && perms.Contains(req))
                    return true;
            }
            return false;
        });

        if (!hasAccess)
            context.Result = new ForbidResult();
    }

    private static async Task<Dictionary<string, HashSet<string>>> GetUrlPermissionsAsync(
        HttpContext httpContext, int userId)
    {
        var cache    = httpContext.RequestServices.GetRequiredService<IMemoryCache>();
        var cacheKey = PermissionCacheKeys.UrlPerms(userId);

        if (cache.TryGetValue(cacheKey, out Dictionary<string, HashSet<string>>? cached)
            && cached is not null)
            return cached;

        var unitOfWork      = httpContext.RequestServices.GetRequiredService<IUnitOfWork>();
        var menuPermissions = await unitOfWork.Users.GetUserMenuPermissionsAsync(userId);

        var map = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var mp in menuPermissions)
        {
            if (string.IsNullOrWhiteSpace(mp.MenuUrl)) continue;

            var url = mp.MenuUrl.Trim().ToLowerInvariant().TrimEnd('/');
            if (!map.TryGetValue(url, out var set))
            {
                set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                map[url] = set;
            }
            foreach (var p in mp.Permissions)
                set.Add(p.ToUpperInvariant());
        }

        cache.Set(cacheKey, map,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(PermissionCacheKeys.TtlMinutes),
                Size = 1
            });

        return map;
    }
}

// ════════════════════════════════════════════════════════════════════════════
// 3. RequireMenuPermission — menuId-scoped DB/cache check
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Allows access only if the user has the given permission on a <b>specific menu ID</b>.
/// Uses DB/cache lookup — does NOT rely on scoped JWT claims.
/// Prefer RequireMenuUrlPermission (URL-based) unless you need menuId precision.
/// Usage: [RequireMenuPermission(menuId: 5, PermissionType.READ)]
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class RequireMenuPermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string[] _scopedRequired; // e.g. ["5:READ"]

    public RequireMenuPermissionAttribute(int menuId, params PermissionType[] permissions)
        => _scopedRequired = permissions.Select(p => $"{menuId}:{p}").ToArray();

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (!user.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var userIdClaim = user.FindFirst("userId")?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var scopedPerms = await GetScopedPermissionsAsync(context.HttpContext, userId);

        if (!_scopedRequired.Any(r => scopedPerms.Contains(r)))
            context.Result = new ForbidResult();
    }

    private static async Task<HashSet<string>> GetScopedPermissionsAsync(
        HttpContext httpContext, int userId)
    {
        var cache    = httpContext.RequestServices.GetRequiredService<IMemoryCache>();
        var cacheKey = PermissionCacheKeys.MenuPerms(userId);

        if (cache.TryGetValue(cacheKey, out HashSet<string>? cached) && cached is not null)
            return cached;

        var unitOfWork      = httpContext.RequestServices.GetRequiredService<IUnitOfWork>();
        var menuPermissions = await unitOfWork.Users.GetUserMenuPermissionsAsync(userId);

        var scopedSet = menuPermissions
            .SelectMany(mp => mp.Permissions.Select(p => $"{mp.MenuId}:{p.ToUpperInvariant()}"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        cache.Set(cacheKey, scopedSet,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(PermissionCacheKeys.TtlMinutes),
                Size = 1
            });
        return scopedSet;
    }
}

// ════════════════════════════════════════════════════════════════════════════
// 4. RequireAllPermissions — AND logic on flat JWT claims
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Requires ALL listed permissions on any menu (AND logic).
/// Reads flat claims from JWT.
/// Usage: [RequireAllPermissions(PermissionType.READ, PermissionType.UPDATE)]
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequireAllPermissionsAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _required;

    public RequireAllPermissionsAttribute(params PermissionType[] permissions)
        => _required = permissions.Select(p => p.ToString()).ToArray();

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (!user.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var claims = user.Claims
            .Where(c => c.Type == "permission")
            .Select(c => c.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!_required.All(p => claims.Contains(p)))
            context.Result = new ForbidResult();
    }
}
