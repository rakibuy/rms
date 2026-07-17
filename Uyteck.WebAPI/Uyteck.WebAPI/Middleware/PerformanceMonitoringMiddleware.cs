// ============================================
// PerformanceMonitoringMiddleware.cs
// ============================================
using System.Diagnostics;
using Uyteck.Application.Services.Implementations;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Middleware;

public class PerformanceMonitoringMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceMonitoringMiddleware> _logger;

    public PerformanceMonitoringMiddleware(RequestDelegate next, ILogger<PerformanceMonitoringMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IMonitoringService monitoring)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestPath = context.Request.Path;
        var requestMethod = context.Request.Method;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMs = stopwatch.ElapsedMilliseconds;

            // Log slow requests (over 1 second)
            if (elapsedMs > 1000)
            {
                await monitoring.LogWarningAsync(
                    $"Slow request detected: {requestMethod} {requestPath} took {elapsedMs}ms",
                    "PerformanceMonitor"
                );
            }

            // Log all requests
            _logger.LogInformation(
                "Request: {Method} {Path} | Status: {StatusCode} | Duration: {Duration}ms",
                requestMethod,
                requestPath,
                context.Response.StatusCode,
                elapsedMs
            );

            // Record metrics
            if (monitoring is MonitoringService monitoringService)
            {
                monitoringService.RecordPerformanceMetric(
                    $"{requestMethod}_{requestPath}",
                    elapsedMs
                );
            }
        }
    }
}