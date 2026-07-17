using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PurchaseOrder;

namespace Uyteck.Application.Services.Interfaces;

public interface IPurchaseOrderService
{
    Task<PurchaseOrderDto?> GetByIdAsync(int id);
    Task<PagedResult<PurchaseOrderDto>> GetPagedAsync(PurchaseOrderFilterDto filter);

    /// <summary>Creates a purchase order in DRAFT status with its line items.</summary>
    Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto, int userId);

    /// <summary>DRAFT → ORDERED. The order is now considered placed with the supplier.</summary>
    Task<PurchaseOrderDto> SubmitAsync(int id);

    /// <summary>Records goods receipt for one or more lines: increments QuantityReceived, writes a PURCHASE
    /// StockMovement (increasing RawMaterial.CurrentStock + updating CostPerUnit) per line via the shared
    /// RawMaterialService helper, and recomputes PurchaseOrder.Status (ORDERED/PARTIALLY_RECEIVED/RECEIVED).</summary>
    Task<PurchaseOrderDto> ReceiveGoodsAsync(int id, ReceiveGoodsDto dto, int userId);

    Task<PurchaseOrderDto> RecordPaymentAsync(int id, RecordPurchasePaymentDto dto);

    Task<PurchaseOrderDto> CancelAsync(int id);
}
