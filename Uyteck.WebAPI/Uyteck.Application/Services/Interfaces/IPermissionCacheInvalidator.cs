namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Invalidates the per-user permission cache used by the URL/menu authorization filters
/// (RequireMenuUrlPermission / RequireMenuPermission — 15-minute IMemoryCache).
/// <para>
/// Call this after ANY change to a user's roles or to a role's menu-permissions, so the
/// next request re-reads fresh permissions from the DB instead of serving stale cached data.
/// Without it, permission changes would silently take up to 15 minutes to apply.
/// </para>
/// </summary>
public interface IPermissionCacheInvalidator
{
    /// <summary>Invalidate cached permissions for a single user.</summary>
    void InvalidateUser(int userId);

    /// <summary>Invalidate cached permissions for many users (e.g. every user in a role).</summary>
    void InvalidateUsers(IEnumerable<int> userIds);
}
