using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IAuditLogService
{
    /// <summary>
    /// Records a single audit event. Fire-and-forget safe — never throws.
    /// </summary>
    Task LogAsync(
        int? userId,
        string action,
        string tableName,
        int? recordId    = null,
        object? oldValues = null,
        object? newValues = null,
        string? ipAddress = null);

    Task<PagedResult<AuditLogDto>> GetLogsAsync(AuditLogFilterDto filter);
}
