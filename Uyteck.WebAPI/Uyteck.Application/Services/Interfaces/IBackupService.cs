using Uyteck.Application.DTOs.Backup;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Shells out to the real PostgreSQL pg_dump/pg_restore binaries (path configured via
/// Backup:PgBinPath) to produce/restore timestamped custom-format dump files under Backup:OutputPath.
/// Gated behind the SuperAdmin role at the controller level — this is genuinely dangerous
/// (restore replaces live data), so it is deliberately NOT exposed to ordinary admin permissions.
/// </summary>
public interface IBackupService
{
    /// <summary>Runs `pg_dump -Fc` (custom format, supports pg_restore) producing a timestamped .dump
    /// file under Backup:OutputPath. Returns the resulting file name + size.</summary>
    Task<CreateBackupResultDto> CreateBackupAsync();

    /// <summary>Lists existing backup files under Backup:OutputPath, newest first.</summary>
    Task<List<BackupFileDto>> ListBackupsAsync();

    /// <summary>Full path to a backup file for download, or null if it doesn't exist / is not a
    /// safe file name (defends against path traversal).</summary>
    string? ResolveBackupFilePath(string fileName);

    /// <summary>Runs `pg_restore --clean --if-exists` against the configured database from the given
    /// backup file. Requires dto.ConfirmationPhrase == "RESTORE" as a strong confirmation gate.</summary>
    Task<RestoreBackupResultDto> RestoreAsync(RestoreBackupDto dto);
}
