using Uyteck.Application.DTOs.User;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Export;

namespace Uyteck.Application.Services.Interfaces;

public interface IUserService
{
    Task<UserDto?> GetByIdAsync(int id);
    Task<PagedResult<UserDto>> GetAllAsync(int pageNumber = 1, int pageSize = 10);
    Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter);
    Task<UserDto> CreateAsync(CreateUserDto dto);
    Task<UserDto> UpdateAsync(int id, UpdateUserDto dto);
    Task<bool> DeleteAsync(int id);
    Task<bool> AssignRolesAsync(int userId, List<int> roleIds);
    Task<List<string>> GetUserPermissionsAsync(int userId);
    Task<bool> HasPermissionAsync(int userId, string permissionCode);

    Task<List<UserDto>> GetUsersForExportAsync(ExportRequest request, UserFilterDto? filter = null);

    // ── Profile (current logged-in user) ───────────────────────────────────
    Task<UserProfileDto> GetMyProfileAsync(int userId);
    Task<UserDto> UpdateMyProfileAsync(int userId, UpdateMyProfileDto dto);
}