using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Menu;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class MenuService : IMenuService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<MenuService> _logger;

    public MenuService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<MenuService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<MenuDto?> GetByIdAsync(int id)
    {
        var menu = await _unitOfWork.Menus.GetByIdAsync(id);
        return menu == null ? null : _mapper.Map<MenuDto>(menu);
    }

    public async Task<PagedResult<MenuDto>> GetAllAsync(int pageNumber = 1, int pageSize = 10)
    {
        var (menus, totalCount) = await _unitOfWork.Menus.GetPagedAsync(pageNumber, pageSize);

        return new PagedResult<MenuDto>
        {
            Items = _mapper.Map<List<MenuDto>>(menus),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<List<MenuDto>> GetAllWithoutPaginationAsync()
    {
        var menus = await _unitOfWork.Menus.GetAllAsync();
        // Filter in memory (not database) to avoid unmapped property issues
        var activeMenus = menus
            .Where(m => m.IsActive == true && m.IsDeleted == false)
            .ToList();
        return _mapper.Map<List<MenuDto>>(activeMenus);
    }

    public async Task<List<MenuDto>> GetMenuHierarchyAsync()
    {
        var menus = await _unitOfWork.Menus.GetMenuHierarchyAsync();
        return _mapper.Map<List<MenuDto>>(menus);
    }

    public async Task<List<MenuDto>> GetUserAuthorizedMenusAsync(int userId)
    {
        var menus = await _unitOfWork.Menus.GetUserAuthorizedMenusAsync(userId);
        return _mapper.Map<List<MenuDto>>(menus);
    }

    public async Task<MenuDto> CreateAsync(CreateMenuDto dto)
    {
        var menu = _mapper.Map<Menu>(dto);

        // Set menu type - validate and normalize
        if (!string.IsNullOrEmpty(dto.MenuType))
        {
            var validMenuTypes = new[] { "PARENT", "CHILD", "EXTERNAL" };
            var menuType = dto.MenuType.ToUpper();
            if (validMenuTypes.Contains(menuType))
            {
                menu.MenuType = menuType;
            }
            else
            {
                menu.MenuType = "CHILD";
            }
        }
        else
        {
            menu.MenuType = "CHILD";
        }

        menu.IsActive = true;
        menu.CreatedAt = DateTime.UtcNow;

        // Calculate level based on parent
        if (dto.ParentMenuId.HasValue)
        {
            var parent = await _unitOfWork.Menus.GetByIdAsync(dto.ParentMenuId.Value);
            if (parent != null)
            {
                menu.Level = (parent.Level ?? 1) + 1;
            }
            else
            {
                menu.Level = 1;
            }
        }
        else
        {
            menu.Level = 1;  // Top level menu
        }

        await _unitOfWork.Menus.AddAsync(menu);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu created: {MenuTitle} (Type: {MenuType})", 
            menu.Title, menu.MenuType);

        return _mapper.Map<MenuDto>(menu);
    }

    public async Task<MenuDto> UpdateAsync(int id, UpdateMenuDto dto)
    {
        var menu = await _unitOfWork.Menus.GetByIdAsync(id);
        if (menu == null)
        {
            throw new KeyNotFoundException($"Menu with ID {id} not found");
        }

        menu.Title = dto.Title;
        menu.Url = dto.Url;
        menu.Icon = dto.Icon;

        // Set menu type - validate and normalize
        if (!string.IsNullOrEmpty(dto.MenuType))
        {
            var validMenuTypes = new[] { "PARENT", "CHILD", "EXTERNAL" };
            var menuType = dto.MenuType.ToUpper();
            if (validMenuTypes.Contains(menuType))
            {
                menu.MenuType = menuType;
            }
        }

        menu.CategoryId   = dto.CategoryId;
        menu.ParentMenuId = dto.ParentMenuId;
        menu.DisplayOrder = dto.DisplayOrder;
        menu.IsActive = dto.IsActive;
        menu.UpdatedAt = DateTime.UtcNow;

        // Recalculate level if parent changed
        if (dto.ParentMenuId.HasValue)
        {
            var parent = await _unitOfWork.Menus.GetByIdAsync(dto.ParentMenuId.Value);
            if (parent != null)
            {
                menu.Level = (parent.Level ?? 1) + 1;
            }
            else
            {
                menu.Level = 1;
            }
        }
        else
        {
            menu.Level = 1;
        }

        await _unitOfWork.Menus.UpdateAsync(menu);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu updated: {MenuId}", id);

        return _mapper.Map<MenuDto>(menu);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var menu = await _unitOfWork.Menus.GetByIdAsync(id);
        if (menu == null) return false;

        if (menu.IsSystem)
            throw new InvalidOperationException("System menus cannot be deleted.");

        menu.IsDeleted = true;
        menu.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Menus.UpdateAsync(menu);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu deleted: {MenuId}", id);

        return true;
    }
}