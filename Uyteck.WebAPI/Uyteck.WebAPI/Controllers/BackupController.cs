// ============================================
// BackupController.cs
// ============================================
using Uyteck.Application.DTOs.Backup;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

/// <summary>Database backup/restore via real pg_dump/pg_restore binaries. Gated behind the SuperAdmin
/// role (not a granular permission) — restore replaces live data, so this is deliberately the highest
/// possible authorization tier rather than something a branch-manager-level role could ever reach.</summary>
[ApiController]
[Route("api/system/backup")]
[Authorize(Roles = "SuperAdmin")]
public class BackupController : ControllerBase
{
    private readonly IBackupService _backupService;
    private readonly ILogger<BackupController> _logger;

    public BackupController(IBackupService backupService, ILogger<BackupController> logger)
    {
        _backupService = backupService;
        _logger = logger;
    }

    /// <summary>Triggers a new pg_dump backup.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CreateBackupResultDto>>> CreateBackup()
    {
        try
        {
            var result = await _backupService.CreateBackupAsync();
            if (!result.Success)
            {
                return BadRequest(new ApiResponse<CreateBackupResultDto> { Success = false, Message = result.Message ?? "Backup failed", Data = result });
            }
            return Ok(new ApiResponse<CreateBackupResultDto> { Success = true, Message = "Backup created successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating backup");
            return BadRequest(new ApiResponse<CreateBackupResultDto> { Success = false, Message = "Error creating backup", Errors = new List<string> { ex.Message } });
        }
    }

    /// <summary>Lists existing backup files (newest first).</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<BackupFileDto>>>> ListBackups()
    {
        try
        {
            var files = await _backupService.ListBackupsAsync();
            return Ok(new ApiResponse<List<BackupFileDto>> { Success = true, Message = "Backups retrieved successfully", Data = files });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing backups");
            return BadRequest(new ApiResponse<List<BackupFileDto>> { Success = false, Message = "Error listing backups", Errors = new List<string> { ex.Message } });
        }
    }

    /// <summary>Downloads a specific backup file.</summary>
    [HttpGet("{fileName}/download")]
    public IActionResult DownloadBackup(string fileName)
    {
        var path = _backupService.ResolveBackupFilePath(fileName);
        if (path == null)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = "Backup file not found" });
        }

        return PhysicalFile(path, "application/octet-stream", fileName);
    }

    /// <summary>Restores the database from a backup file. Requires ConfirmationPhrase == "RESTORE".
    /// DANGEROUS — replaces all live data with the backup's contents.</summary>
    [HttpPost("restore")]
    public async Task<ActionResult<ApiResponse<RestoreBackupResultDto>>> Restore([FromBody] RestoreBackupDto dto)
    {
        try
        {
            var result = await _backupService.RestoreAsync(dto);
            if (!result.Success)
            {
                return BadRequest(new ApiResponse<RestoreBackupResultDto> { Success = false, Message = result.Message ?? "Restore failed", Data = result });
            }

            _logger.LogWarning("Database restore executed from file {FileName} by {User}", dto.FileName, User.Identity?.Name);
            return Ok(new ApiResponse<RestoreBackupResultDto> { Success = true, Message = "Database restored successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring backup");
            return BadRequest(new ApiResponse<RestoreBackupResultDto> { Success = false, Message = "Error restoring backup", Errors = new List<string> { ex.Message } });
        }
    }
}
