using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.RawMaterial;

namespace Uyteck.Application.Services.Interfaces;

public interface IRawMaterialService
{
    Task<RawMaterialDto?> GetByIdAsync(int id);
    Task<PagedResult<RawMaterialDto>> GetPagedAsync(RawMaterialFilterDto filter);
    Task<RawMaterialDto> CreateAsync(CreateRawMaterialDto dto);
    Task<RawMaterialDto> UpdateAsync(int id, CreateRawMaterialDto dto);
    Task<bool> DeleteAsync(int id);

    Task<List<RawMaterialDto>> GetLowStockAsync(int? branchId);

    /// <summary>Simplification (accepted scope cut): surfaces PURCHASE batches with an upcoming ExpiryDate
    /// regardless of how much of that specific batch has since been consumed — no FIFO batch-depletion tracking.</summary>
    Task<List<ExpiringBatchDto>> GetExpiringAsync(int? branchId, int daysAhead);

    /// <summary>Manual stock correction — writes an ADJUSTMENT StockMovement via the shared helper.</summary>
    Task<RawMaterialDto> RecordAdjustmentAsync(int rawMaterialId, StockAdjustmentDto dto, int userId);

    /// <summary>Single source of truth for mutating RawMaterial.CurrentStock — always pairs the stock change
    /// with a StockMovement insert inside a DB transaction. OPENING/PURCHASE increase; CONSUMPTION/RETURN
    /// decrease; ADJUSTMENT direction is given by isIncrease. Negative stock is allowed (never throws for
    /// insufficient stock) — callers that must block on insufficient stock should check before calling.</summary>
    Task ApplyStockMovementAsync(
        int rawMaterialId, int branchId, string movementType, decimal quantity, bool? isIncrease,
        decimal? unitCost, DateTime? expiryDate, string? referenceType, int? referenceId,
        string? notes, int userId);
}
