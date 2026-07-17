using Uyteck.Application.DTOs.Public;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>Backs the unauthenticated PublicMenuController — read-only, no RBAC.</summary>
public interface IPublicMenuService
{
    /// <summary>Restaurant profile info + active categories/items (Availability != HIDDEN) for a branch.</summary>
    Task<PublicMenuDto?> GetMenuForBranchAsync(int branchId);

    /// <summary>Resolves a scanned table QR code to its branch/table-number.</summary>
    Task<PublicTableInfoDto?> GetTableInfoAsync(int tableId);
}
