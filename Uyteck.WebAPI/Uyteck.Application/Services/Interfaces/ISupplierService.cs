using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Supplier;

namespace Uyteck.Application.Services.Interfaces;

public interface ISupplierService
{
    Task<SupplierDto?> GetByIdAsync(int id);
    Task<PagedResult<SupplierDto>> GetPagedAsync(SupplierFilterDto filter);
    Task<SupplierDto> CreateAsync(CreateSupplierDto dto);
    Task<SupplierDto> UpdateAsync(int id, CreateSupplierDto dto);
    Task<bool> DeleteAsync(int id);

    /// <summary>Sum of (TotalAmount - PaidAmount) across the supplier's non-cancelled purchase orders.</summary>
    Task<SupplierDueDto> GetDueAsync(int supplierId);

    Task<List<SupplierPurchaseHistoryItemDto>> GetPurchaseHistoryAsync(int supplierId);
}
