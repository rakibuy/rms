using Uyteck.Application.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Uyteck.Application.Services.Implementations;

public class MonitoringService : IMonitoringService
{
    private readonly ILogger<MonitoringService> _logger;
    private readonly List<Dictionary<string, object>> _errorLogs = new();
    private readonly List<Dictionary<string, object>> _warningLogs = new();
    private readonly Dictionary<string, object> _performanceMetrics = new(); // ? Changed to object
    private readonly object _lockObj = new();

    public MonitoringService(ILogger<MonitoringService> logger)
    {
        _logger = logger;
    }

    public Task LogErrorAsync(string message, Exception? exception, string? source = null)
    {
        var errorLog = new Dictionary<string, object>
        {
            ["Timestamp"] = DateTime.UtcNow,
            ["Message"] = message,
            ["Source"] = source ?? "Unknown",
            ["Exception"] = exception?.ToString() ?? "N/A",
            ["StackTrace"] = exception?.StackTrace ?? "N/A"
        };

        lock (_lockObj)
        {
            _errorLogs.Add(errorLog);
            if (_errorLogs.Count > 1000) _errorLogs.RemoveAt(0);
        }

        _logger.LogError(exception, "ERROR: {Message} | Source: {Source}", message, source);
        return Task.CompletedTask;
    }

    public Task LogWarningAsync(string message, string? source = null)
    {
        var warningLog = new Dictionary<string, object>
        {
            ["Timestamp"] = DateTime.UtcNow,
            ["Message"] = message,
            ["Source"] = source ?? "Unknown"
        };

        lock (_lockObj)
        {
            _warningLogs.Add(warningLog);
            if (_warningLogs.Count > 1000) _warningLogs.RemoveAt(0);
        }

        _logger.LogWarning("WARNING: {Message} | Source: {Source}", message, source);
        return Task.CompletedTask;
    }

    public Task LogInfoAsync(string message, string? source = null)
    {
        _logger.LogInformation("INFO: {Message} | Source: {Source}", message, source);
        return Task.CompletedTask;
    }

    public Task<Dictionary<string, object>> GetSystemHealthAsync()
    {
        var process = Process.GetCurrentProcess();

        var health = new Dictionary<string, object>
        {
            ["Status"] = "Healthy",
            ["Timestamp"] = DateTime.UtcNow,
            ["ProcessName"] = process.ProcessName,
            ["WorkingSet"] = $"{process.WorkingSet64 / 1024 / 1024} MB",
            ["PrivateMemory"] = $"{process.PrivateMemorySize64 / 1024 / 1024} MB",
            ["TotalProcessorTime"] = process.TotalProcessorTime.ToString(),
            ["ThreadCount"] = process.Threads.Count,
            ["TotalErrors"] = _errorLogs.Count,
            ["TotalWarnings"] = _warningLogs.Count
        };

        return Task.FromResult(health);
    }

    public Task<Dictionary<string, object>> GetPerformanceMetricsAsync()
    {
        lock (_lockObj)
        {
            return Task.FromResult(new Dictionary<string, object>(_performanceMetrics));
        }
    }

    public Task<List<Dictionary<string, object>>> GetErrorLogsAsync(DateTime? fromDate = null, int limit = 100)
    {
        lock (_lockObj)
        {
            var logs = _errorLogs.AsEnumerable();

            if (fromDate.HasValue)
            {
                logs = logs.Where(l => (DateTime)l["Timestamp"] >= fromDate.Value);
            }

            return Task.FromResult(logs.Take(limit).ToList());
        }
    }

    public Task<List<Dictionary<string, object>>> GetWarningLogsAsync(DateTime? fromDate = null, int limit = 100)
    {
        lock (_lockObj)
        {
            var logs = _warningLogs.AsEnumerable();

            if (fromDate.HasValue)
            {
                logs = logs.Where(l => (DateTime)l["Timestamp"] >= fromDate.Value);
            }

            return Task.FromResult(logs.Take(limit).ToList());
        }
    }

    public void RecordPerformanceMetric(string metricName, long value)
    {
        lock (_lockObj)
        {
            _performanceMetrics[metricName] = value; // ? Now works
        }
    }
}