using Microsoft.EntityFrameworkCore;
using Uyteck.Application.DTOs.AppSetting;
using Uyteck.Application.DTOs.Public;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Backs the unauthenticated PublicMenuController. Reuses IMenuItemService/IMenuItemCategoryService/
/// IAppSettingService for the underlying reads rather than duplicating their query logic, then reshapes into
/// the deliberately-narrower PublicMenuDto (no cost price, no SKU, no internal-only fields).</summary>
public class PublicMenuService : IPublicMenuService
{
    private readonly IMenuItemService _menuItemService;
    private readonly IMenuItemCategoryService _menuItemCategoryService;
    private readonly IAppSettingService _appSettingService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;

    public PublicMenuService(
        IMenuItemService menuItemService,
        IMenuItemCategoryService menuItemCategoryService,
        IAppSettingService appSettingService,
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor)
    {
        _menuItemService = menuItemService;
        _menuItemCategoryService = menuItemCategoryService;
        _appSettingService = appSettingService;
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
    }

    public async Task<PublicMenuDto?> GetMenuForBranchAsync(int branchId)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(branchId);
        if (branch == null || !branch.IsActive)
        {
            return null;
        }

        // Restaurant profile info — reuse the existing Restaurant AppSettings (Phase 1), don't duplicate.
        var settingsPage = await _appSettingService.GetPagedAsync(new AppSettingFilterDto
        {
            Category = "Restaurant",
            Page = 1,
            PageSize = 100
        });
        var settings = settingsPage.Items.ToDictionary(s => s.SettingKey, s => s.SettingValue ?? string.Empty);
        string Setting(string key) => settings.TryGetValue(key, out var v) ? v : string.Empty;

        var categories = await _menuItemCategoryService.GetAllWithoutPaginationAsync();
        var items = await _menuItemService.GetAllWithoutPaginationAsync();

        var visibleItems = items
            .Where(i => i.IsActive && i.Availability != MenuItemAvailability.HIDDEN.ToString()
                        && (i.BranchId == null || i.BranchId == branchId))
            .ToList();

        var categoryDtos = categories
            .Where(c => c.IsActive && (c.BranchId == null || c.BranchId == branchId))
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new PublicMenuCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                DisplayOrder = c.DisplayOrder,
                Items = visibleItems
                    .Where(i => i.CategoryId == c.Id)
                    .Select(i => new PublicMenuItemDto
                    {
                        Id = i.Id,
                        Name = i.Name,
                        Description = i.Description,
                        ImageUrl = i.ImageUrl,
                        Price = i.Price,
                        Variants = i.Variants.Select(v => new PublicMenuItemVariantDto
                        {
                            Id = v.Id,
                            Name = v.Name,
                            Price = v.Price,
                            IsDefault = v.IsDefault
                        }).ToList(),
                        Addons = new List<PublicMenuAddonDto>() // filled below (needs Addon lookup)
                    })
                    .ToList()
            })
            .Where(c => c.Items.Count > 0)
            .ToList();

        // Resolve addon names/prices for the visible items (active addons only).
        var db = _dbContextAccessor.GetDbContext();
        var itemIds = visibleItems.Select(i => i.Id).ToList();
        var addonLinks = await db.Set<MenuItemAddon>()
            .Include(ma => ma.Addon)
            .Where(ma => itemIds.Contains(ma.MenuItemId) && ma.Addon.IsActive && ma.Addon.IsDeleted == false)
            .ToListAsync();

        var addonsByItem = addonLinks
            .GroupBy(ma => ma.MenuItemId)
            .ToDictionary(g => g.Key, g => g.Select(ma => new PublicMenuAddonDto
            {
                Id = ma.AddonId,
                Name = ma.Addon.Name,
                ExtraPrice = ma.Addon.ExtraPrice
            }).ToList());

        foreach (var category in categoryDtos)
        {
            foreach (var item in category.Items)
            {
                if (addonsByItem.TryGetValue(item.Id, out var addons))
                {
                    item.Addons = addons;
                }
            }
        }

        return new PublicMenuDto
        {
            BranchId = branchId,
            RestaurantName = Setting("Restaurant:Name") is { Length: > 0 } n ? n : branch.Name,
            LogoUrl = settings.TryGetValue("Restaurant:LogoUrl", out var logo) ? logo : null,
            Address = Setting("Restaurant:Address") is { Length: > 0 } addr ? addr : branch.Address,
            Phone = Setting("Restaurant:Phone") is { Length: > 0 } phone ? phone : branch.Phone,
            Currency = settings.TryGetValue("Restaurant:Currency", out var currency) ? currency : null,
            Categories = categoryDtos
        };
    }

    public async Task<PublicTableInfoDto?> GetTableInfoAsync(int tableId)
    {
        var table = await _unitOfWork.Tables.GetByIdAsync(tableId);
        if (table == null)
        {
            return null;
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(table.BranchId);

        return new PublicTableInfoDto
        {
            TableId = table.Id,
            BranchId = table.BranchId,
            BranchName = branch?.Name ?? string.Empty,
            TableNumber = table.TableNumber,
            Status = table.Status
        };
    }
}
