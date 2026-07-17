using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.StockTransfer;

namespace Uyteck.Application.Services.Interfaces;

public interface IStockTransferService
{
    Task<StockTransferDto?> GetByIdAsync(int id);
    Task<PagedResult<StockTransferDto>> GetPagedAsync(StockTransferFilterDto filter);

    /// <summary>Creates a PENDING transfer request. No stock moves yet.</summary>
    Task<StockTransferDto> CreateAsync(CreateStockTransferDto dto, int userId);

    /// <summary>PENDING → APPROVED. Records ApprovedByUserId. No stock moves yet.</summary>
    Task<StockTransferDto> ApproveAsync(int id, int approverUserId);

    /// <summary>APPROVED → IN_TRANSIT. Deducts stock at the source branch via the shared
    /// RawMaterialService.ApplyStockMovementAsync helper (MovementType=TRANSFER_OUT).</summary>
    Task<StockTransferDto> ShipAsync(int id);

    /// <summary>IN_TRANSIT → RECEIVED. Resolves (case-insensitive name match) or creates the matching
    /// RawMaterial row at the destination branch, then increases its stock via the shared helper
    /// (MovementType=TRANSFER_IN).</summary>
    Task<StockTransferDto> ReceiveAsync(int id);

    /// <summary>Cancels a transfer — only allowed from PENDING/APPROVED, i.e. before any stock has moved.</summary>
    Task<StockTransferDto> CancelAsync(int id);
}
