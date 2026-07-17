using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using Uyteck.Application.DTOs.Backup;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Shells out to pg_dump.exe/pg_restore.exe (System.Diagnostics.Process) rather than an EF-Core/JSON
/// logical export — appsettings.json's Backup:PgBinPath confirms real PostgreSQL client binaries are
/// installed on this box, so there's no reason to build a weaker fallback. Connection details (host,
/// port, database, username, password) are parsed from ConnectionStrings:DefaultConnection via
/// NpgsqlConnectionStringBuilder — password is passed to the child process via the PGPASSWORD
/// environment variable (the standard non-interactive way to authenticate pg_dump/pg_restore) rather
/// than a command-line argument, so it never shows up in a process list.
/// </summary>
public class BackupService : IBackupService
{
    private readonly IConfiguration _config;
    private readonly ILogger<BackupService> _logger;

    // Backup file names are always "uyteck-backup-yyyyMMdd-HHmmss.dump" — this pattern is also used to
    // validate any caller-supplied file name before it ever touches Path.Combine/File I/O (defends
    // against path traversal such as "../../appsettings.json").
    private static readonly Regex SafeFileNamePattern = new(@"^uyteck-backup-\d{8}-\d{6}\.dump$", RegexOptions.Compiled);

    public BackupService(IConfiguration config, ILogger<BackupService> logger)
    {
        _config = config;
        _logger = logger;
    }

    private string PgBinPath   => _config["Backup:PgBinPath"]   ?? @"C:\Program Files\PostgreSQL\18\bin";
    private string OutputPath  => _config["Backup:OutputPath"]  ?? "wwwroot/backups";

    private NpgsqlConnectionStringBuilder ConnectionInfo =>
        new(_config.GetConnectionString("DefaultConnection"));

    private string OutputDirectory
    {
        get
        {
            var dir = Path.IsPathRooted(OutputPath) ? OutputPath : Path.Combine(AppContext.BaseDirectory, OutputPath);
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public async Task<CreateBackupResultDto> CreateBackupAsync()
    {
        var pgDump = Path.Combine(PgBinPath, "pg_dump.exe");
        if (!File.Exists(pgDump))
        {
            // Fall back to the extension-less name in case this ever runs on a non-Windows box.
            pgDump = Path.Combine(PgBinPath, "pg_dump");
        }

        if (!File.Exists(pgDump))
        {
            return new CreateBackupResultDto
            {
                Success = false,
                BackupMethod = "pg_dump",
                Message = $"pg_dump executable not found at '{PgBinPath}'. Check Backup:PgBinPath in appsettings.json."
            };
        }

        var conn = ConnectionInfo;
        var fileName = $"uyteck-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}.dump";
        var fullPath = Path.Combine(OutputDirectory, fileName);

        var args = new List<string>
        {
            "-h", conn.Host ?? "localhost",
            "-p", (conn.Port > 0 ? conn.Port : 5432).ToString(),
            "-U", conn.Username ?? "postgres",
            "-Fc", // custom format — compressed, restorable with pg_restore
            "-f", fullPath,
            conn.Database ?? "UyteckRmsDb"
        };

        var (exitCode, stdOut, stdErr) = await RunProcessAsync(pgDump, args, conn.Password);

        if (exitCode != 0 || !File.Exists(fullPath))
        {
            _logger.LogError("pg_dump failed (exit {ExitCode}): {StdErr}", exitCode, stdErr);
            return new CreateBackupResultDto
            {
                Success = false,
                BackupMethod = "pg_dump",
                Message = $"pg_dump failed with exit code {exitCode}: {Truncate(stdErr)}"
            };
        }

        var size = new FileInfo(fullPath).Length;
        _logger.LogInformation("Backup created: {FileName} ({Size} bytes)", fileName, size);

        return new CreateBackupResultDto
        {
            Success      = true,
            FileName     = fileName,
            SizeBytes    = size,
            BackupMethod = "pg_dump",
            Message      = "Backup created successfully"
        };
    }

    public Task<List<BackupFileDto>> ListBackupsAsync()
    {
        var dir = OutputDirectory;
        var files = Directory.Exists(dir)
            ? Directory.GetFiles(dir, "uyteck-backup-*.dump")
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTimeUtc)
                .Select(f => new BackupFileDto
                {
                    FileName     = f.Name,
                    SizeBytes    = f.Length,
                    CreatedAt    = f.CreationTimeUtc,
                    BackupMethod = "pg_dump"
                })
                .ToList()
            : new List<BackupFileDto>();

        return Task.FromResult(files);
    }

    public string? ResolveBackupFilePath(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || !SafeFileNamePattern.IsMatch(fileName))
        {
            return null;
        }

        var fullPath = Path.Combine(OutputDirectory, fileName);
        return File.Exists(fullPath) ? fullPath : null;
    }

    public async Task<RestoreBackupResultDto> RestoreAsync(RestoreBackupDto dto)
    {
        if (!string.Equals(dto.ConfirmationPhrase?.Trim(), "RESTORE", StringComparison.Ordinal))
        {
            return new RestoreBackupResultDto
            {
                Success = false,
                Message = "Confirmation phrase must be exactly 'RESTORE'. Restore aborted."
            };
        }

        var filePath = ResolveBackupFilePath(dto.FileName);
        if (filePath == null)
        {
            return new RestoreBackupResultDto { Success = false, Message = "Backup file not found." };
        }

        var pgRestore = Path.Combine(PgBinPath, "pg_restore.exe");
        if (!File.Exists(pgRestore))
        {
            pgRestore = Path.Combine(PgBinPath, "pg_restore");
        }

        if (!File.Exists(pgRestore))
        {
            return new RestoreBackupResultDto
            {
                Success = false,
                Message = $"pg_restore executable not found at '{PgBinPath}'. Check Backup:PgBinPath in appsettings.json."
            };
        }

        var conn = ConnectionInfo;

        var args = new List<string>
        {
            "-h", conn.Host ?? "localhost",
            "-p", (conn.Port > 0 ? conn.Port : 5432).ToString(),
            "-U", conn.Username ?? "postgres",
            "-d", conn.Database ?? "UyteckRmsDb",
            "--clean", "--if-exists", "--no-owner", "--no-privileges",
            filePath
        };

        var (exitCode, stdOut, stdErr) = await RunProcessAsync(pgRestore, args, conn.Password);

        // pg_restore commonly exits non-zero even on a "mostly successful" restore (harmless warnings
        // about missing roles/extensions) — treat "restored" as success unless stderr looks fatal AND
        // the exit code is non-zero. We still surface the full stderr in the message either way.
        var looksFatal = exitCode != 0 && stdErr.Contains("FATAL", StringComparison.OrdinalIgnoreCase);

        if (looksFatal)
        {
            _logger.LogError("pg_restore failed (exit {ExitCode}): {StdErr}", exitCode, stdErr);
            return new RestoreBackupResultDto
            {
                Success = false,
                Message = $"pg_restore failed with exit code {exitCode}: {Truncate(stdErr)}"
            };
        }

        _logger.LogWarning("Database restored from backup {FileName} (exit code {ExitCode})", dto.FileName, exitCode);

        return new RestoreBackupResultDto
        {
            Success = true,
            Message = exitCode == 0
                ? "Database restored successfully."
                : $"Database restored with warnings (pg_restore exit code {exitCode}): {Truncate(stdErr)}"
        };
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr)> RunProcessAsync(
        string fileName, List<string> args, string? pgPassword)
    {
        var psi = new ProcessStartInfo
        {
            FileName               = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        if (!string.IsNullOrEmpty(pgPassword))
        {
            psi.Environment["PGPASSWORD"] = pgPassword;
        }

        using var process = new Process { StartInfo = psi };
        process.Start();

        var stdOutTask = process.StandardOutput.ReadToEndAsync();
        var stdErrTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();
        var stdOut = await stdOutTask;
        var stdErr = await stdErrTask;

        return (process.ExitCode, stdOut, stdErr);
    }

    private static string Truncate(string? value, int maxLength = 1000) =>
        string.IsNullOrEmpty(value) ? string.Empty : (value.Length <= maxLength ? value : value[..maxLength]);
}
