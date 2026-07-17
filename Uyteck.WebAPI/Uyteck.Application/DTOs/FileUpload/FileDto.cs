namespace Uyteck.Application.DTOs.FileUpload;

public class FileInfoDto
{
    public string FileName    { get; set; } = string.Empty;
    public string Url         { get; set; } = string.Empty;
    public string Folder      { get; set; } = string.Empty;
    public long   SizeBytes   { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }

    public string SizeFormatted => SizeBytes switch
    {
        < 1024          => $"{SizeBytes} B",
        < 1024 * 1024   => $"{SizeBytes / 1024.0:F1} KB",
        _               => $"{SizeBytes / (1024.0 * 1024):F1} MB"
    };
}

public class FileUploadResult
{
    public bool      Success   { get; set; }
    public string?   Error     { get; set; }
    public FileInfoDto? File   { get; set; }
}
