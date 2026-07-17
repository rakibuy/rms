using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.StockTransfer;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Inter-branch stock transfer workflow: CreateAsync (PENDING) → ApproveAsync (APPROVED) →
/// ShipAsync (IN_TRANSIT, deducts source stock) → ReceiveAsync (RECEIVED, resolves/creates the
/// destination RawMaterial row and increases its stock). All stock mutation is delegated to the shared
/// RawMaterialService.ApplyStockMovementAsync helper (TRANSFER_OUT / TRANSFER_IN) — never duplicated here.</summary>
public class StockTransferService : IStockTransferService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IRawMaterialService _rawMaterialService;
    private readonly IMapper _mapper;
    private readonly ILogger<StockTransferService> _logger;

    public StockTransferService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IRawMaterialService rawMaterialService,
        IMapper mapper,
        ILogger<StockTransferService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _rawMaterialService = rawMaterialService;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<StockTransferDto?> GetByIdAsync(int id)
    {
        var entity = await _unitOfWork.StockTransfers.GetByIdWithDetailsAsync(id);
        return entity == null ? null : _mapper.Map<StockTransferDto>(entity);
    }

    public async Task<PagedResult<StockTransferDto>> GetPagedAsync(StockTransferFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.StockTransfers.GetPagedAsync(
            filter.BranchId, filter.Status, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<StockTransferDto>
        {
            Items = _mapper.Map<List<StockTransferDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<StockTransferDto> CreateAsync(CreateStockTransferDto dto, int userId)
    {
        if (dto.FromBranchId == dto.ToBranchId)
        {
            throw new InvalidOperationException("Source and destination branch must be different");
        }

        if (dto.Quantity <= 0)
        {
            throw new InvalidOperationException("Transfer quantity must be greater than zero");
        }

        var fromBranch = await _unitOfWork.Branches.GetByIdAsync(dto.FromBranchId);
        if (fromBranch == null)
        {
            throw new InvalidOperationException("Source branch was not found");
        }

        var toBranch = await _unitOfWork.Branches.GetByIdAsync(dto.ToBranchId);
        if (toBranch == null)
        {
            throw new InvalidOperationException("Destination branch was not found");
        }

        var rawMaterial = await _unitOfWork.RawMaterials.GetByIdAsync(dto.FromRawMaterialId);
        if (rawMaterial == null)
        {
            throw new InvalidOperationException("Selected raw material was not found");
        }

        if (rawMaterial.BranchId != dto.FromBranchId)
        {
            throw new InvalidOperationException("Selected raw material does not belong to the source branch");
        }

        var transfer = new StockTransfer
        {
            FromBranchId      = dto.FromBranchId,
            ToBranchId        = dto.ToBranchId,
            FromRawMaterialId = dto.FromRawMaterialId,
            Quantity          = dto.Quantity,
            Status            = StockTransferStatus.PENDING.ToString(),
            RequestedByUserId = userId,
            TransferDate      = DateTime.UtcNow,
            Notes             = dto.Notes,
            CreatedAt         = DateTime.UtcNow,
            UpdatedAt         = DateTime.UtcNow
        };

        await _unitOfWork.StockTransfers.AddAsync(transfer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Stock transfer requested: {Quantity} of raw material {RawMaterialId} from branch {FromBranchId} to {ToBranchId}",
            dto.Quantity, dto.FromRawMaterialId, dto.FromBranchId, dto.ToBranchId);

        return await LoadDtoAsync(transfer.Id);
    }

    public async Task<StockTransferDto> ApproveAsync(int id, int approverUserId)
    {
        var transfer = await GetRequiredAsync(id);

        if (transfer.Status != StockTransferStatus.PENDING.ToString())
        {
            throw new InvalidOperationException("Only pending transfers can be approved");
        }

        transfer.Status           = StockTransferStatus.APPROVED.ToString();
        transfer.ApprovedByUserId = approverUserId;
        transfer.UpdatedAt        = DateTime.UtcNow;

        await _unitOfWork.StockTransfers.UpdateAsync(transfer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Stock transfer {Id} approved by user {ApproverUserId}", id, approverUserId);

        return await LoadDtoAsync(id);
    }

    public async Task<StockTransferDto> ShipAsync(int id)
    {
        var transfer = await GetRequiredAsync(id);

        if (transfer.Status != StockTransferStatus.APPROVED.ToString())
        {
            throw new InvalidOperationException("Only approved transfers can be shipped");
        }

        // Deduct stock at the source branch via the shared helper — single source of truth for
        // RawMaterial.CurrentStock mutation + the paired StockMovement ledger row.
        await _rawMaterialService.ApplyStockMovementAsync(
            transfer.FromRawMaterialId, transfer.FromBranchId, StockMovementType.TRANSFER_OUT.ToString(),
            transfer.Quantity, isIncrease: null,
            unitCost: null, expiryDate: null,
            referenceType: "StockTransfer", referenceId: transfer.Id,
            notes: $"Transfer to branch {transfer.ToBranchId}", userId: transfer.RequestedByUserId);

        transfer.Status    = StockTransferStatus.IN_TRANSIT.ToString();
        transfer.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.StockTransfers.UpdateAsync(transfer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Stock transfer {Id} shipped — {Quantity} deducted from branch {FromBranchId}",
            id, transfer.Quantity, transfer.FromBranchId);

        return await LoadDtoAsync(id);
    }

    public async Task<StockTransferDto> ReceiveAsync(int id)
    {
        var transfer = await GetRequiredAsync(id);

        if (transfer.Status != StockTransferStatus.IN_TRANSIT.ToString())
        {
            throw new InvalidOperationException("Only in-transit transfers can be received");
        }

        var db = _dbContextAccessor.GetDbContext();

        var sourceMaterial = await db.Set<RawMaterial>().FirstOrDefaultAsync(r => r.Id == transfer.FromRawMaterialId);
        if (sourceMaterial == null)
        {
            throw new InvalidOperationException("Source raw material no longer exists");
        }

        // Resolve (case-insensitive name match) or create the matching RawMaterial row at the destination branch.
        var destMaterial = await db.Set<RawMaterial>().FirstOrDefaultAsync(r =>
            r.BranchId == transfer.ToBranchId && r.Name.ToLower() == sourceMaterial.Name.ToLower());

        if (destMaterial == null)
        {
            destMaterial = new RawMaterial
            {
                Name         = sourceMaterial.Name,
                Unit         = sourceMaterial.Unit,
                CostPerUnit  = sourceMaterial.CostPerUnit,
                ReorderLevel = sourceMaterial.ReorderLevel,
                BranchId     = transfer.ToBranchId,
                CurrentStock = 0,
                IsActive     = true,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow,
                IsDeleted    = false
            };

            db.Set<RawMaterial>().Add(destMaterial);
            await db.SaveChangesAsync(); // flush to get destMaterial.Id

            _logger.LogInformation("New raw material '{Name}' auto-created at branch {BranchId} to receive stock transfer {TransferId}",
                destMaterial.Name, transfer.ToBranchId, transfer.Id);
        }

        // Increase stock at the destination branch via the shared helper.
        await _rawMaterialService.ApplyStockMovementAsync(
            destMaterial.Id, transfer.ToBranchId, StockMovementType.TRANSFER_IN.ToString(),
            transfer.Quantity, isIncrease: null,
            unitCost: null, expiryDate: null,
            referenceType: "StockTransfer", referenceId: transfer.Id,
            notes: $"Transfer from branch {transfer.FromBranchId}", userId: transfer.RequestedByUserId);

        transfer.Status       = StockTransferStatus.RECEIVED.ToString();
        transfer.ReceivedDate = DateTime.UtcNow;
        transfer.UpdatedAt    = DateTime.UtcNow;

        await _unitOfWork.StockTransfers.UpdateAsync(transfer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Stock transfer {Id} received — {Quantity} added to raw material {RawMaterialId} at branch {ToBranchId}",
            id, transfer.Quantity, destMaterial.Id, transfer.ToBranchId);

        return await LoadDtoAsync(id);
    }

    public async Task<StockTransferDto> CancelAsync(int id)
    {
        var transfer = await GetRequiredAsync(id);

        if (transfer.Status is not (nameof(StockTransferStatus.PENDING) or nameof(StockTransferStatus.APPROVED)))
        {
            throw new InvalidOperationException("Only pending or approved transfers can be cancelled — stock has already moved for this transfer");
        }

        transfer.Status    = StockTransferStatus.CANCELLED.ToString();
        transfer.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.StockTransfers.UpdateAsync(transfer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Stock transfer {Id} cancelled", id);

        return await LoadDtoAsync(id);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task<StockTransfer> GetRequiredAsync(int id)
    {
        var transfer = await _unitOfWork.StockTransfers.GetByIdAsync(id);
        if (transfer == null)
        {
            throw new KeyNotFoundException($"Stock transfer with ID {id} not found");
        }
        return transfer;
    }

    private async Task<StockTransferDto> LoadDtoAsync(int id)
    {
        var reloaded = await _unitOfWork.StockTransfers.GetByIdWithDetailsAsync(id);
        return _mapper.Map<StockTransferDto>(reloaded!);
    }
}
