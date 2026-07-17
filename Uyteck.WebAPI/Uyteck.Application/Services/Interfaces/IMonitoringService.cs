namespace Uyteck.Application.Services.Interfaces;

public interface IMonitoringService
{
    Task LogErrorAsync(string message, Exception? exception, string? source = null);
    Task LogWarningAsync(string message, string? source = null);
    Task LogInfoAsync(string message, string? source = null);
    Task<Dictionary<string, object>> GetSystemHealthAsync();
    Task<Dictionary<string, object>> GetPerformanceMetricsAsync();
    Task<List<Dictionary<string, object>>> GetErrorLogsAsync(DateTime? fromDate = null, int limit = 100);
    Task<List<Dictionary<string, object>>> GetWarningLogsAsync(DateTime? fromDate = null, int limit = 100);
}