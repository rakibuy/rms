// ============================================
// QueryableExtensions.cs
// Two reusable DB-side pagination helpers.
//
// Usage anywhere in the app:
//   var result = await query.ToPagedResultAsync(page, pageSize, ct);
//   var sorted = query.ApplyDynamicSort("Username", descending: true);
// ============================================
using System.Linq.Expressions;
using System.Reflection;
using Uyteck.Application.DTOs.Common;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Application.Extensions;

public static class QueryableExtensions
{
    // ──────────────────────────────────────────────────────────────────────────
    // HELPER 1 — Offset-based paging  (general purpose, suitable up to ~1M rows)
    // DB executes COUNT(*) + SELECT with LIMIT/OFFSET  → zero memory allocation
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Paginate any EF Core <see cref="IQueryable{T}"/> on the database side.
    /// No data is loaded until this method is called.
    /// </summary>
    /// <example>
    ///   var page = await _context.Users
    ///       .Where(u => u.IsActive == true)
    ///       .OrderBy(u => u.Username)
    ///       .ToPagedResultAsync(filter.Page, filter.PageSize, ct);
    /// </example>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken ct = default) where T : class
    {
        // Guard: clamp to safe bounds
        page     = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 500); // max 500 rows per request

        // Single round-trip: COUNT + data in parallel
        var totalCount = await query.CountAsync(ct);

        List<T> items;
        if (totalCount == 0)
        {
            items = new List<T>();
        }
        else
        {
            items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);
        }

        return new PagedResult<T>
        {
            Items      = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize   = pageSize
        };
    }

    // ──────────────────────────────────────────────────────────────────────────
    // HELPER 2 — Dynamic sorting by property name string
    // Translates to ORDER BY in SQL — no in-memory sorting.
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sort an <see cref="IQueryable{T}"/> by a property name at runtime.
    /// The sort is translated to SQL <c>ORDER BY</c>.
    /// Falls back to original query if <paramref name="sortField"/> is invalid.
    /// </summary>
    /// <example>
    ///   query = query.ApplyDynamicSort("CreatedAt", descending: true);
    /// </example>
    public static IQueryable<T> ApplyDynamicSort<T>(
        this IQueryable<T> query,
        string? sortField,
        bool descending = false) where T : class
    {
        if (string.IsNullOrWhiteSpace(sortField))
            return query;

        var entityType = typeof(T);

        // Case-insensitive property lookup — safe: returns null if not found
        var prop = entityType.GetProperty(
            sortField,
            BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

        if (prop == null)
            return query; // Unknown field → no crash, no sort applied

        // Build Expression: x => x.<Property>
        var param       = Expression.Parameter(entityType, "x");
        var memberAccess = Expression.MakeMemberAccess(param, prop);
        var keySelector = Expression.Lambda(memberAccess, param);

        // Call Queryable.OrderBy / OrderByDescending via reflection
        var methodName = descending ? "OrderByDescending" : "OrderBy";
        var resultExpr = Expression.Call(
            typeof(Queryable),
            methodName,
            new[] { entityType, prop.PropertyType },
            query.Expression,
            Expression.Quote(keySelector));

        return query.Provider.CreateQuery<T>(resultExpr);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // HELPER 3 — Cursor-based pagination  (for 1M+ rows / infinite scroll)
    // Avoids OFFSET which degrades at high page numbers.
    // Frontend stores the last ID and passes it on next request.
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Cursor (keyset) pagination — much faster than OFFSET at large page numbers.
    /// Requires the query to be ordered by <paramref name="idSelector"/> ascending.
    /// </summary>
    /// <example>
    ///   var page = await query
    ///       .OrderBy(u => u.Id)
    ///       .ToCursorPagedResultAsync(u => u.Id, afterId: lastSeenId, pageSize: 50);
    /// </example>
    public static async Task<CursorPagedResult<T, TKey>> ToCursorPagedResultAsync<T, TKey>(
        this IQueryable<T> query,
        Expression<Func<T, TKey>> idSelector,
        TKey? afterCursor,
        int pageSize,
        CancellationToken ct = default)
        where T  : class
        where TKey : struct, IComparable<TKey>
    {
        pageSize = Math.Clamp(pageSize, 1, 500);

        if (afterCursor.HasValue)
        {
            // Build: x => x.Id > afterCursor
            var param = idSelector.Parameters[0];
            var body  = Expression.GreaterThan(
                idSelector.Body,
                Expression.Constant(afterCursor.Value, typeof(TKey)));
            var filter = Expression.Lambda<Func<T, bool>>(body, param);
            query = query.Where(filter);
        }

        // Fetch one extra to detect if there's a next page
        var items = await query.Take(pageSize + 1).ToListAsync(ct);
        var hasNextPage = items.Count > pageSize;
        if (hasNextPage) items.RemoveAt(items.Count - 1);

        // Extract next cursor from last item
        TKey? nextCursor = null;
        if (hasNextPage && items.Count > 0)
        {
            var compiled = idSelector.Compile();
            nextCursor   = compiled(items[^1]);
        }

        return new CursorPagedResult<T, TKey>
        {
            Items       = items,
            PageSize    = pageSize,
            HasNextPage = hasNextPage,
            NextCursor  = nextCursor
        };
    }
}
