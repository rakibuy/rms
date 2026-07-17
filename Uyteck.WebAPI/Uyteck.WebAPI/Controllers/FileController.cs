using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.FileUpload;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FileController : ControllerBase
{
    private readonly IFileStorageService _storage;

    public FileController(IFileStorageService storage) => _storage = storage;

    /// <summary>POST /api/file/upload?folder=avatars — multipart upload, max 10 MB</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<ApiResponse<FileUploadResult>>> Upload(
        IFormFile file,
        [FromQuery] string folder = "general")
    {
        if (file == null || file.Length == 0)
            return BadRequest(new ApiResponse<FileUploadResult> { Success = false, Message = "No file received." });

        using var stream = file.OpenReadStream();
        var result = await _storage.SaveFileAsync(stream, file.FileName, file.ContentType, folder);

        if (!result.Success)
            return BadRequest(new ApiResponse<FileUploadResult> { Success = false, Message = result.Error, Data = result });

        return Ok(new ApiResponse<FileUploadResult> { Success = true, Message = "File uploaded successfully.", Data = result });
    }

    /// <summary>GET /api/file?folder=avatars — list files. Omit folder for all.</summary>
    [HttpGet]
    public ActionResult<ApiResponse<List<FileInfoDto>>> List([FromQuery] string? folder = null)
    {
        var files = _storage.ListFiles(folder).ToList();
        return Ok(new ApiResponse<List<FileInfoDto>>
        {
            Success = true,
            Message = $"{files.Count} file(s) found",
            Data    = files
        });
    }

    /// <summary>DELETE /api/file?folder=avatars&amp;fileName=abc.jpg</summary>
    [HttpDelete]
    public ActionResult<ApiResponse<bool>> Delete([FromQuery] string folder, [FromQuery] string fileName)
    {
        if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(fileName))
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "folder and fileName are required." });

        var deleted = _storage.DeleteFile(folder, fileName);
        if (!deleted)
            return NotFound(new ApiResponse<bool> { Success = false, Message = "File not found." });

        return Ok(new ApiResponse<bool> { Success = true, Message = "File deleted.", Data = true });
    }
}
