using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.FileUpload;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Stores uploaded files on the local disk under wwwroot/uploads/{folder}/.
/// Files are served as static files via UseStaticFiles() at /uploads/{folder}/{file}.
/// Swap with CloudFileStorageService (S3/Cloudinary) without changing any controller.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private readonly IConfiguration _config;
    private readonly ILogger<LocalFileStorageService> _logger;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg",
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".csv", ".txt", ".zip"
    };

    private string UploadRoot =>
        Path.Combine(Directory.GetCurrentDirectory(), _config["FileStorage:UploadPath"] ?? "wwwroot/uploads");

    private string BaseUrl =>
        _config["FileStorage:BaseUrl"] ?? string.Empty;

    public LocalFileStorageService(IConfiguration config, ILogger<LocalFileStorageService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<FileUploadResult> SaveFileAsync(Stream stream, string originalFileName, string contentType, string folder = "general")
    {
        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return new FileUploadResult { Success = false, Error = $"File type '{ext}' is not allowed." };

        var maxMb = int.TryParse(_config["FileStorage:MaxFileSizeMB"], out var mb) ? mb : 10;
        if (stream.Length > maxMb * 1024 * 1024)
            return new FileUploadResult { Success = false, Error = $"File exceeds maximum size of {maxMb} MB." };

        folder = SanitizeFolder(folder);
        var dir = Path.Combine(UploadRoot, folder);
        Directory.CreateDirectory(dir);

        // Unique filename: timestamp + random + original name (sanitized)
        var safeName  = SanitizeFileName(Path.GetFileNameWithoutExtension(originalFileName));
        var fileName  = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N[..6]}{safeName}{ext}";
        var fullPath  = Path.Combine(dir, fileName);

        try
        {
            using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            stream.Position = 0;
            await stream.CopyToAsync(fs);

            var info = new FileInfo(fullPath);
            return new FileUploadResult
            {
                Success = true,
                File    = new FileInfoDto
                {
                    FileName    = fileName,
                    Url         = GetFileUrl(folder, fileName),
                    Folder      = folder,
                    SizeBytes   = info.Length,
                    ContentType = contentType,
                    UploadedAt  = DateTime.UtcNow
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving file {FileName}", fileName);
            return new FileUploadResult { Success = false, Error = "Failed to save file." };
        }
    }

    public IEnumerable<FileInfoDto> ListFiles(string? folder = null)
    {
        var baseDir = string.IsNullOrWhiteSpace(folder)
            ? UploadRoot
            : Path.Combine(UploadRoot, SanitizeFolder(folder));

        if (!Directory.Exists(baseDir)) yield break;

        var searchOpt = string.IsNullOrWhiteSpace(folder) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (var file in new DirectoryInfo(baseDir).GetFiles("*", searchOpt).OrderByDescending(f => f.LastWriteTimeUtc))
        {
            var rel    = Path.GetRelativePath(UploadRoot, file.FullName);
            var parts  = rel.Replace('\\', '/').Split('/');
            var fld    = parts.Length > 1 ? parts[0] : "general";
            var fname  = parts.Last();

            yield return new FileInfoDto
            {
                FileName    = fname,
                Url         = GetFileUrl(fld, fname),
                Folder      = fld,
                SizeBytes   = file.Length,
                ContentType = GetMimeType(file.Extension),
                UploadedAt  = file.LastWriteTimeUtc
            };
        }
    }

    public bool DeleteFile(string folder, string fileName)
    {
        var path = Path.Combine(UploadRoot, SanitizeFolder(folder), SanitizeFileName(fileName) + Path.GetExtension(fileName));

        // Re-build safe path from the pieces
        folder   = SanitizeFolder(folder);
        fileName = Path.GetFileName(fileName); // strip any path separators
        path     = Path.Combine(UploadRoot, folder, fileName);

        // Path traversal guard
        var canonical = Path.GetFullPath(path);
        if (!canonical.StartsWith(Path.GetFullPath(UploadRoot), StringComparison.OrdinalIgnoreCase))
            return false;

        if (!File.Exists(canonical)) return false;
        File.Delete(canonical);
        _logger.LogInformation("Deleted file {Path}", canonical);
        return true;
    }

    public string GetFileUrl(string folder, string fileName) =>
        $"{BaseUrl}/uploads/{SanitizeFolder(folder)}/{fileName}";

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string SanitizeFolder(string folder) =>
        string.Concat(folder.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')).ToLower();

    private static string SanitizeFileName(string name) =>
        string.Concat(name.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')).ToLower();

    private static string GetMimeType(string ext) => ext.ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png"            => "image/png",
        ".gif"            => "image/gif",
        ".webp"           => "image/webp",
        ".svg"            => "image/svg+xml",
        ".pdf"            => "application/pdf",
        ".doc"            => "application/msword",
        ".docx"           => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xlsx"           => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".csv"            => "text/csv",
        ".txt"            => "text/plain",
        ".zip"            => "application/zip",
        _                 => "application/octet-stream"
    };
}
