using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MenuItem;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class MenuItemService : IMenuItemService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<MenuItemService> _logger;

    public MenuItemService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<MenuItemService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<MenuItemDto?> GetByIdAsync(int id)
    {
        var item = await _unitOfWork.MenuItems.GetByIdWithDetailsAsync(id);
        return item == null ? null : _mapper.Map<MenuItemDto>(item);
    }

    public async Task<PagedResult<MenuItemDto>> GetPagedAsync(MenuItemFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.MenuItems.GetPagedAsync(
            filter.Search, filter.CategoryId, filter.BranchId,
            filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<MenuItemDto>
        {
            Items = _mapper.Map<List<MenuItemDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<MenuItemDto>> GetAllWithoutPaginationAsync()
    {
        var (items, _) = await _unitOfWork.MenuItems.GetPagedAsync(
            null, null, null, "Name", 1, 1, 1000);
        return _mapper.Map<List<MenuItemDto>>(items);
    }

    public async Task<MenuItemDto> CreateAsync(CreateMenuItemDto dto)
    {
        var category = await _unitOfWork.Repository<MenuItemCategory>().GetByIdAsync(dto.CategoryId);
        if (category == null)
        {
            throw new InvalidOperationException("Selected category was not found");
        }

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new InvalidOperationException("Selected branch was not found");
            }
        }

        await ValidateAddonIdsAsync(dto.AddonIds);

        var item = _mapper.Map<MenuItem>(dto);
        item.CreatedAt = DateTime.UtcNow;
        item.UpdatedAt = DateTime.UtcNow;
        item.IsDeleted = false;

        await _unitOfWork.MenuItems.AddAsync(item);
        await _unitOfWork.SaveChangesAsync(); // flush to get item.Id

        ApplyVariants(item.Id, dto.Variants);
        await ApplyAddonsAsync(item.Id, dto.AddonIds);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu item created: {Name}", item.Name);

        var created = await _unitOfWork.MenuItems.GetByIdWithDetailsAsync(item.Id);
        return _mapper.Map<MenuItemDto>(created);
    }

    public async Task<MenuItemDto> UpdateAsync(int id, CreateMenuItemDto dto)
    {
        var item = await _unitOfWork.MenuItems.GetByIdAsync(id);
        if (item == null)
        {
            throw new KeyNotFoundException($"Menu item with ID {id} not found");
        }

        var category = await _unitOfWork.Repository<MenuItemCategory>().GetByIdAsync(dto.CategoryId);
        if (category == null)
        {
            throw new InvalidOperationException("Selected category was not found");
        }

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new InvalidOperationException("Selected branch was not found");
            }
        }

        await ValidateAddonIdsAsync(dto.AddonIds);

        item.CategoryId   = dto.CategoryId;
        item.Name         = dto.Name;
        item.Description  = dto.Description;
        item.ImageUrl      = dto.ImageUrl;
        item.Price         = dto.Price;
        item.CostPrice     = dto.CostPrice;
        item.TaxPercent    = dto.TaxPercent;
        item.VatPercent    = dto.VatPercent;
        item.Availability  = dto.Availability;
        item.BranchId      = dto.BranchId;
        item.IsActive      = dto.IsActive;
        item.UpdatedAt     = DateTime.UtcNow;

        await _unitOfWork.MenuItems.UpdateAsync(item);

        // Replace-all-variants-on-update: simplest correct approach.
        await ReplaceVariantsAsync(id, dto.Variants);
        await ApplyAddonsAsync(id, dto.AddonIds);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu item updated: {Id}", id);

        var updated = await _unitOfWork.MenuItems.GetByIdWithDetailsAsync(id);
        return _mapper.Map<MenuItemDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var item = await _unitOfWork.MenuItems.GetByIdAsync(id);
        if (item == null) return false;

        item.IsDeleted = true;
        item.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.MenuItems.UpdateAsync(item);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu item deleted: {Id}", id);

        return true;
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task ValidateAddonIdsAsync(List<int> addonIds)
    {
        if (addonIds == null || addonIds.Count == 0) return;

        var db = _dbContextAccessor.GetDbContext();
        var distinctIds = addonIds.Distinct().ToList();
        var foundCount = await db.Set<Addon>()
            .Where(a => distinctIds.Contains(a.Id) && a.IsDeleted == false)
            .CountAsync();

        if (foundCount != distinctIds.Count)
        {
            throw new InvalidOperationException("One or more selected addons were not found");
        }
    }

    /// <summary>Adds fresh variant rows for a newly created item (no existing rows to remove).</summary>
    private void ApplyVariants(int menuItemId, List<MenuItemVariantInputDto> variants)
    {
        var db = _dbContextAccessor.GetDbContext();
        foreach (var v in variants ?? new List<MenuItemVariantInputDto>())
        {
            db.Set<MenuItemVariant>().Add(new MenuItemVariant
            {
                MenuItemId   = menuItemId,
                Name         = v.Name,
                Price        = v.Price,
                IsDefault    = v.IsDefault,
                DisplayOrder = v.DisplayOrder
            });
        }
    }

    /// <summary>Replaces all variant rows for an existing item with the submitted list.</summary>
    private async Task ReplaceVariantsAsync(int menuItemId, List<MenuItemVariantInputDto> variants)
    {
        var db = _dbContextAccessor.GetDbContext();
        var existing = await db.Set<MenuItemVariant>()
            .Where(v => v.MenuItemId == menuItemId)
            .ToListAsync();

        db.Set<MenuItemVariant>().RemoveRange(existing);

        ApplyVariants(menuItemId, variants);
    }

    /// <summary>Syncs the MenuItemAddon join rows to match the submitted addon-id list.</summary>
    private async Task ApplyAddonsAsync(int menuItemId, List<int> addonIds)
    {
        var db = _dbContextAccessor.GetDbContext();
        var desiredIds = (addonIds ?? new List<int>()).Distinct().ToList();

        var existing = await db.Set<MenuItemAddon>()
            .Where(ma => ma.MenuItemId == menuItemId)
            .ToListAsync();

        var toRemove = existing.Where(ma => !desiredIds.Contains(ma.AddonId)).ToList();
        var existingIds = existing.Select(ma => ma.AddonId).ToHashSet();
        var toAdd = desiredIds.Where(id => !existingIds.Contains(id)).ToList();

        if (toRemove.Count > 0)
        {
            db.Set<MenuItemAddon>().RemoveRange(toRemove);
        }

        foreach (var addonId in toAdd)
        {
            db.Set<MenuItemAddon>().Add(new MenuItemAddon
            {
                MenuItemId = menuItemId,
                AddonId    = addonId
            });
        }
    }
}
