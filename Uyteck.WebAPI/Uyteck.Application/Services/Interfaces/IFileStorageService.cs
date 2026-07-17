using Uyteck.Application.DTOs.FileUpload;

namespace Uyteck.Application.Services.Interfaces;

public interface IFileStorageService
{
    Task<FileUploadResult> SaveFileAsync(Stream stream, string originalFileName, string contentType, string folder = "general");
    IEnumerable<FileInfoDto> ListFiles(string? folder = null);
    bool DeleteFile(string folder, string fileName);
    string GetFileUrl(string folder, string fileName);
}
