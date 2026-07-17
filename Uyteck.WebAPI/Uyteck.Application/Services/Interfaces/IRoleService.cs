using Uyteck.Application.DTOs.Role;
using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IRoleService
{
    Task<RoleDto?> GetByIdAsync(int id);
    Task<PagedResult<RoleDto>> GetAllAsync(int pageNumber = 1, int pageSize = 10);
    Task<List<RoleDto>> GetAllWithoutPaginationAsync();
    Task<RoleDto> CreateAsync(CreateRoleDto dto);
    Task<RoleDto> UpdateAsync(int id, CreateRoleDto dto);
    Task<bool> DeleteAsync(int id);
    Task<bool> AssignPermissionsAsync(AssignPermissionsDto dto, int assignedBy);
    Task<List<RoleDto>> GetRoleHierarchyAsync(int roleId);
}