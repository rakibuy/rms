using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Role;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class RoleService : IRoleService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<RoleService> _logger;

    public RoleService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<RoleService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<RoleDto?> GetByIdAsync(int id)
    {
        var role = await _unitOfWork.Roles.GetRoleWithPermissionsAsync(id);
        return role == null ? null : _mapper.Map<RoleDto>(role);
    }

    public async Task<PagedResult<RoleDto>> GetAllAsync(int pageNumber = 1, int pageSize = 10)
    {
        var (roles, totalCount) = await _unitOfWork.Roles.GetPagedAsync(pageNumber, pageSize);

        return new PagedResult<RoleDto>
        {
            Items = _mapper.Map<List<RoleDto>>(roles),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<List<RoleDto>> GetAllWithoutPaginationAsync()
    {
        var roles = await _unitOfWork.Roles.GetAllAsync();
        var activeRoles = roles.Where(r => r.IsDeleted == false).ToList();
        return _mapper.Map<List<RoleDto>>(activeRoles);
    }

    public async Task<RoleDto> CreateAsync(CreateRoleDto dto)
    {
        var existing = await _unitOfWork.Roles.GetByNameAsync(dto.Name);
        if (existing != null)
        {
            throw new InvalidOperationException("Role with this name already exists");
        }

        var role = _mapper.Map<Role>(dto);

        if (dto.ParentRoleId.HasValue)
        {
            var parent = await _unitOfWork.Roles.GetByIdAsync(dto.ParentRoleId.Value);
            if (parent != null)
            {
                role.HierarchyLevel = parent.HierarchyLevel + 1;
            }
        }

        await _unitOfWork.Roles.AddAsync(role);
        await _unitOfWork.SaveChangesAsync();

        if (dto.PermissionIds.Any())
        {
            await _unitOfWork.Roles.AssignPermissionsToRoleAsync(role.Id, dto.PermissionIds, 1);
        }

        _logger.LogInformation("Role created: {RoleName}", role.Name);

        return _mapper.Map<RoleDto>(role);
    }

    public async Task<RoleDto> UpdateAsync(int id, CreateRoleDto dto)
    {
        var role = await _unitOfWork.Roles.GetByIdAsync(id);
        if (role == null)
        {
            throw new KeyNotFoundException($"Role with ID {id} not found");
        }

        role.Name = dto.Name;
        role.Description = dto.Description;
        role.ParentRoleId = dto.ParentRoleId;
        role.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Roles.UpdateAsync(role);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Role updated: {RoleId}", id);

        return _mapper.Map<RoleDto>(role);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var role = await _unitOfWork.Roles.GetByIdAsync(id);
        if (role == null) return false;

        if (role.IsSystem)
            throw new InvalidOperationException("System roles cannot be deleted.");

        role.IsDeleted = true;
        role.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Roles.UpdateAsync(role);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Role deleted: {RoleId}", id);

        return true;
    }

    public async Task<bool> AssignPermissionsAsync(AssignPermissionsDto dto, int assignedBy)
    {
        await _unitOfWork.Roles.AssignPermissionsToRoleAsync(dto.RoleId, dto.PermissionIds, assignedBy);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Permissions assigned to role: {RoleId}", dto.RoleId);

        return true;
    }

    public async Task<List<RoleDto>> GetRoleHierarchyAsync(int roleId)
    {
        var roles = await _unitOfWork.Roles.GetRoleHierarchyAsync(roleId);
        return _mapper.Map<List<RoleDto>>(roles);
    }
}
