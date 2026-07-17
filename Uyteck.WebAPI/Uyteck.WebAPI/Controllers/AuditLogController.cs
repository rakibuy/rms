using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

/// <summary>
/// Read-only audit log viewer.
/// Who did what, when — filterable by user, action, table, date range.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuditLogController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<AuditLogController> _logger;

    public AuditLogController(IAuditLogService auditLogService, ILogger<AuditLogController> logger)
    {
        _auditLogService = auditLogService;
        _logger          = logger;
    }

    /// <summary>
    /// GET /api/auditlog — paginated audit logs with optional filters.
    /// </summary>
    [HttpPost("list")]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> GetLogs(
        [FromBody] AuditLogFilterDto filter)
    {
        try
        {
            var result = await _auditLogService.GetLogsAsync(filter);
            return Ok(new ApiResponse<PagedResult<AuditLogDto>>
            {
                Success = true,
                Message = $"{result.TotalCount} audit log entries found",
                Data    = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving audit logs");
            return BadRequest(new ApiResponse<PagedResult<AuditLogDto>>
            {
                Success = false,
                Message = "Error retrieving audit logs"
            });
        }
    }
}
