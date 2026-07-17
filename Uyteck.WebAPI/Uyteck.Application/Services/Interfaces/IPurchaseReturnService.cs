using Uyteck.Application.DTOs.PurchaseReturn;

namespace Uyteck.Application.Services.Interfaces;

public interface IPurchaseReturnService
{
    Task<PurchaseReturnDto?> GetByIdAsync(int id);
    Task<List<PurchaseReturnDto>> GetByPurchaseOrderIdAsync(int purchaseOrderId);

    /// <summary>Validates the return quantity against what was actually received on that purchase order line,
    /// then writes a RETURN StockMovement (decreasing stock) via the shared RawMaterialService helper.</summary>
    Task<PurchaseReturnDto> CreateAsync(CreatePurchaseReturnDto dto, int userId);
}
