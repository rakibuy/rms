// ============================================
// UserController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.User;
using Uyteck.Application.DTOs.Export;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IExportService _exportService;
    private readonly ILogger<UserController> _logger;

    public UserController(IUserService userService, IExportService exportService, ILogger<UserController> logger)
    {
        _userService = userService;
        _exportService = exportService;
        _logger = logger;
    }

    /// <summary>
    /// Get user by ID - Requires READ permission
    /// </summary>
    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]  // ? ???? READ permission ????? ????? ?????
    public async Task<ActionResult<ApiResponse<UserDto>>> GetById(int id)
    {
        try
        {
            var user = await _userService.GetByIdAsync(id);

            if (user == null)
            {
                return NotFound(new ApiResponse<UserDto>
                {
                    Success = false,
                    Message = "User not found"
                });
            }

            return Ok(new ApiResponse<UserDto>
            {
                Success = true,
                Message = "User retrieved successfully",
                Data = user
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user {UserId}", id);
            return BadRequest(new ApiResponse<UserDto>
            {
                Success = false,
                Message = "Error retrieving user",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get all users with pagination - Requires READ permission
    /// </summary>
    [HttpGet]
    [RequirePermission(PermissionType.READ)]  // ? List ????? ???? READ ?????
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var users = await _userService.GetAllAsync(page, pageSize);

            return Ok(new ApiResponse<PagedResult<UserDto>>
            {
                Success = true,
                Message = "Users retrieved successfully",
                Data = users
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving users");
            return BadRequest(new ApiResponse<PagedResult<UserDto>>
            {
                Success = false,
                Message = "Error retrieving users",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get paginated users with filters and sorting - Server-side pagination
    /// </summary>
    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> GetPaged([FromBody] UserFilterDto filter)
    {
        try
        {
            var users = await _userService.GetPagedAsync(filter);

            return Ok(new ApiResponse<PagedResult<UserDto>>
            {
                Success = true,
                Message = "Users retrieved successfully",
                Data = users
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paginated users");
            return BadRequest(new ApiResponse<PagedResult<UserDto>>
            {
                Success = false,
                Message = "Error retrieving users",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Create new user - Requires CREATE permission
    /// </summary>
    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]  // ? ???? user ???? ???? CREATE ?????
    public async Task<ActionResult<ApiResponse<UserDto>>> Create([FromBody] CreateUserDto dto)
    {
        try
        {
            var user = await _userService.CreateAsync(dto);

            return CreatedAtAction(nameof(GetById), new { id = user.Id }, new ApiResponse<UserDto>
            {
                Success = true,
                Message = "User created successfully",
                Data = user
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            return BadRequest(new ApiResponse<UserDto>
            {
                Success = false,
                Message = "Error creating user",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Update user - Requires UPDATE permission
    /// </summary>
    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]  // ? Edit ???? UPDATE ?????
    public async Task<ActionResult<ApiResponse<UserDto>>> Update(int id, [FromBody] UpdateUserDto dto)
    {
        try
        {
            var user = await _userService.UpdateAsync(id, dto);

            return Ok(new ApiResponse<UserDto>
            {
                Success = true,
                Message = "User updated successfully",
                Data = user
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<UserDto>
            {
                Success = false,
                Message = "User not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user {UserId}", id);
            return BadRequest(new ApiResponse<UserDto>
            {
                Success = false,
                Message = "Error updating user",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Delete user - Requires DELETE permission
    /// </summary>
    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]  // ? Delete ???? DELETE ?????
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _userService.DeleteAsync(id);

            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "User not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "User deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting user",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get user permissions
    /// </summary>
    [HttpGet("{id}/permissions")]
    public async Task<ActionResult<ApiResponse<List<string>>>> GetUserPermissions(int id)
    {
        try
        {
            var permissions = await _userService.GetUserPermissionsAsync(id);

            return Ok(new ApiResponse<List<string>>
            {
                Success = true,
                Message = "Permissions retrieved successfully",
                Data = permissions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions for user {UserId}", id);
            return BadRequest(new ApiResponse<List<string>>
            {
                Success = false,
                Message = "Error retrieving permissions",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Assign roles to user - Requires UPDATE permission
    /// </summary>
    [HttpPost("{id}/assign-roles")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<bool>>> AssignRoles(int id, [FromBody] AssignRolesDto dto)
    {
        try
        {
            var result = await _userService.AssignRolesAsync(id, dto.RoleIds);

            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "User not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Roles assigned successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning roles to user {UserId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error assigning roles",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    // ─── Profile endpoints ──────────────────────────────────────────────────

    /// <summary>
    /// GET /api/user/me — Returns the full profile of the currently authenticated user
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetMyProfile()
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            if (userId == 0) return Unauthorized();

            var profile = await _userService.GetMyProfileAsync(userId);
            return Ok(new ApiResponse<UserProfileDto> { Success = true, Data = profile });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<UserProfileDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving profile for current user");
            return BadRequest(new ApiResponse<UserProfileDto> { Success = false, Message = "Error retrieving profile" });
        }
    }

    /// <summary>
    /// PUT /api/user/me — Updates editable profile fields of the current user
    /// </summary>
    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateMyProfile([FromBody] UpdateMyProfileDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            if (userId == 0) return Unauthorized();

            var result = await _userService.UpdateMyProfileAsync(userId, dto);
            return Ok(new ApiResponse<UserDto> { Success = true, Data = result, Message = "Profile updated" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<UserDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating profile for current user");
            return BadRequest(new ApiResponse<UserDto> { Success = false, Message = "Error updating profile" });
        }
    }

    /// <summary>
    /// Export users to Excel or PDF format (Using ClosedXML - No License Required!)
    /// </summary>
    [HttpPost("export")]
    [RequirePermission(PermissionType.EXPORT)]
    public async Task<IActionResult> ExportUsers([FromBody] ExportRequest request)
    {
        try
        {
            _logger.LogInformation("=== EXPORT REQUEST RECEIVED ===");
            _logger.LogInformation("Request Format (enum): {Format} (value: {FormatValue})", request.Format, (int)request.Format);
            _logger.LogInformation("Request Scope (enum): {Scope} (value: {ScopeValue})", request.Scope, (int)request.Scope);
            _logger.LogInformation("Request FromDate: {FromDate}, ToDate: {ToDate}", request.FromDate, request.ToDate);

            // Get users based on export request
            var users = await _userService.GetUsersForExportAsync(request);

            if (!users.Any())
            {
                _logger.LogWarning("No users found for export");
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "No users found for export"
                });
            }

            byte[] fileBytes;
            string contentType;
            string fileName;

            try
            {
                // Use title from request or default
                string exportTitle = string.IsNullOrEmpty(request.Title) ? "User Report" : request.Title;
                
                // Generate export based on format
                if (request.Format == ExportFormat.Excel)
                {
                    _logger.LogInformation("Generating Excel export with {Count} users, Title: {Title}", users.Count, exportTitle);
                    fileBytes = _exportService.ExportToExcel(users, "Users", exportTitle);
                    contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    fileName = $"Users_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    _logger.LogInformation("Excel file generated: {Size} bytes", fileBytes?.Length ?? 0);
                }
                else if (request.Format == ExportFormat.PDF)
                {
                    _logger.LogInformation("Generating PDF export with {Count} users, Title: {Title}", users.Count, exportTitle);
                    fileBytes = _exportService.ExportToPdf(users, exportTitle);
                    contentType = "application/pdf";
                    fileName = $"Users_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                    _logger.LogInformation("PDF file generated: {Size} bytes", fileBytes?.Length ?? 0);
                }
                else
                {
                    _logger.LogError("Unknown export format: {Format}", request.Format);
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = $"Unknown export format: {request.Format}",
                        Errors = new List<string> { $"Supported formats are Excel (0) and PDF (1), received: {request.Format}" }
                    });
                }

                if (fileBytes == null || fileBytes.Length == 0)
                {
                    _logger.LogError("Export service returned empty file");
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Failed to generate export file - file is empty",
                        Errors = new List<string> { "The export service generated an empty file" }
                    });
                }

                _logger.LogInformation("Users exported successfully. Format: {Format}, Size: {Size} bytes, Count: {Count}", 
                    request.Format, fileBytes.Length, users.Count);

                // Return file with proper headers
                return File(fileBytes, contentType, fileName);
            }
            catch (Exception exportEx)
            {
                _logger.LogError(exportEx, "Error during file generation. Format: {Format}", request.Format);
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Error generating {(request.Format == ExportFormat.Excel ? "Excel" : "PDF")} file",
                    Errors = new List<string> { exportEx.Message }
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting users");
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Error exporting users",
                Errors = new List<string> { ex.Message, ex.InnerException?.Message ?? "" }
            });
        }
    }
}

public class AssignRolesDto
{
    public List<int> RoleIds { get; set; } = new();
}