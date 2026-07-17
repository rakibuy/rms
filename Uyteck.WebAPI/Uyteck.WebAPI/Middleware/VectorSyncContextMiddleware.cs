using Uyteck.Infrastructure.Data;

namespace Uyteck.WebAPI.Middleware;

/// <summary>
/// Middleware that injects the current request's IServiceProvider into the
/// ApplicationDbContext so the SaveChangesAsync auto-sync hook can create
/// new DI scopes for fire-and-forget vector sync operations.
///
/// This runs once per request before the request pipeline, ensuring every
/// DbContext instance resolved in that request has provider access.
/// </summary>
public class VectorSyncContextMiddleware
{
    private readonly RequestDelegate _next;

    public VectorSyncContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext dbContext)
    {
        // Inject the scoped service provider (for this request) into DbContext
        // so SaveChangesAsync can create a new scope for vector sync
        dbContext.SetServiceProvider(context.RequestServices);

        await _next(context);
    }
}
