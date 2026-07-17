using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.RawMaterial;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class RawMaterialService : IRawMaterialService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<RawMaterialService> _logger;

    private static readonly string[] ValidMovementTypes = Enum.GetNames(typeof(StockMovementType));

    public RawMaterialService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<RawMaterialService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<RawMaterialDto?> GetByIdAsync(int id)
    {
        var item = await _unitOfWork.RawMaterials.GetByIdWithBranchAsync(id);
        return item == null ? null : _mapper.Map<RawMaterialDto>(item);
    }

    public async Task<PagedResult<RawMaterialDto>> GetPagedAsync(RawMaterialFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.RawMaterials.GetPagedAsync(
            filter.Search, filter.BranchId, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<RawMaterialDto>
        {
            Items = _mapper.Map<List<RawMaterialDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<RawMaterialDto> CreateAsync(CreateRawMaterialDto dto)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        var material = _mapper.Map<RawMaterial>(dto);
        material.CurrentStock = 0;
        material.CostPerUnit  = 0;
        material.CreatedAt    = DateTime.UtcNow;
        material.UpdatedAt    = DateTime.UtcNow;
        material.IsDeleted    = false;

        await _unitOfWork.RawMaterials.AddAsync(material);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Raw material created: {Name}", material.Name);

        var created = await _unitOfWork.RawMaterials.GetByIdWithBranchAsync(material.Id);
        return _mapper.Map<RawMaterialDto>(created);
    }

    public async Task<RawMaterialDto> UpdateAsync(int id, CreateRawMaterialDto dto)
    {
        var material = await _unitOfWork.RawMaterials.GetByIdAsync(id);
        if (material == null)
        {
            throw new KeyNotFoundException($"Raw material with ID {id} not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        // Note: CurrentStock/CostPerUnit are intentionally NOT touched here — they are maintained
        // exclusively via ApplyStockMovementAsync (purchase receive / adjustment / consumption).
        material.Name         = dto.Name;
        material.Unit         = dto.Unit;
        material.ReorderLevel = dto.ReorderLevel;
        material.BranchId     = dto.BranchId;
        material.IsActive     = dto.IsActive;
        material.UpdatedAt    = DateTime.UtcNow;

        await _unitOfWork.RawMaterials.UpdateAsync(material);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Raw material updated: {Id}", id);

        var updated = await _unitOfWork.RawMaterials.GetByIdWithBranchAsync(id);
        return _mapper.Map<RawMaterialDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var material = await _unitOfWork.RawMaterials.GetByIdAsync(id);
        if (material == null) return false;

        material.IsDeleted = true;
        material.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.RawMaterials.UpdateAsync(material);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Raw material deleted: {Id}", id);

        return true;
    }

    public async Task<List<RawMaterialDto>> GetLowStockAsync(int? branchId)
    {
        var items = await _unitOfWork.RawMaterials.GetLowStockAsync(branchId);
        return _mapper.Map<List<RawMaterialDto>>(items);
    }

    public async Task<List<ExpiringBatchDto>> GetExpiringAsync(int? branchId, int daysAhead)
    {
        var from = DateTime.UtcNow;
        var to   = DateTime.UtcNow.AddDays(daysAhead);

        var batches = await _unitOfWork.RawMaterials.GetExpiringPurchaseBatchesAsync(branchId, from, to);

        return batches.Select(m => new ExpiringBatchDto
        {
            RawMaterialId   = m.RawMaterialId,
            RawMaterialName = m.RawMaterial.Name,
            Quantity        = m.Quantity,
            ExpiryDate      = m.ExpiryDate!.Value,
            PurchasedAt     = m.CreatedAt
        }).ToList();
    }

    public async Task<RawMaterialDto> RecordAdjustmentAsync(int rawMaterialId, StockAdjustmentDto dto, int userId)
    {
        if (dto.Quantity <= 0)
        {
            throw new InvalidOperationException("Adjustment quantity must be greater than zero");
        }

        var material = await _unitOfWork.RawMaterials.GetByIdAsync(rawMaterialId);
        if (material == null)
        {
            throw new KeyNotFoundException($"Raw material with ID {rawMaterialId} not found");
        }

        await ApplyStockMovementAsync(
            rawMaterialId, material.BranchId, StockMovementType.ADJUSTMENT.ToString(), dto.Quantity, dto.IsIncrease,
            unitCost: null, expiryDate: null, referenceType: "Manual", referenceId: null,
            notes: dto.Notes, userId: userId);

        _logger.LogInformation("Stock adjustment recorded for raw material {Id}: {Sign}{Quantity}",
            rawMaterialId, dto.IsIncrease ? "+" : "-", dto.Quantity);

        var updated = await _unitOfWork.RawMaterials.GetByIdWithBranchAsync(rawMaterialId);
        return _mapper.Map<RawMaterialDto>(updated!);
    }

    /// <summary>Single source of truth for mutating RawMaterial.CurrentStock. Always writes the StockMovement
    /// ledger row alongside the stock change in the same SaveChangesAsync call. OPENING/PURCHASE increase;
    /// CONSUMPTION/RETURN decrease; ADJUSTMENT direction comes from isIncrease. Stock is allowed to go negative
    /// (e.g. consumption outrunning recorded purchases) — this never throws for insufficient stock.</summary>
    public async Task ApplyStockMovementAsync(
        int rawMaterialId, int branchId, string movementType, decimal quantity, bool? isIncrease,
        decimal? unitCost, DateTime? expiryDate, string? referenceType, int? referenceId,
        string? notes, int userId)
    {
        if (!ValidMovementTypes.Contains(movementType))
        {
            throw new InvalidOperationException($"Movement type must be one of: {string.Join(", ", ValidMovementTypes)}");
        }

        if (quantity <= 0)
        {
            throw new InvalidOperationException("Stock movement quantity must be greater than zero");
        }

        var db = _dbContextAccessor.GetDbContext();
        var material = await db.Set<RawMaterial>().FirstOrDefaultAsync(r => r.Id == rawMaterialId);
        if (material == null)
        {
            throw new KeyNotFoundException($"Raw material with ID {rawMaterialId} not found");
        }

        bool increases = movementType switch
        {
            nameof(StockMovementType.OPENING)  => true,
            nameof(StockMovementType.PURCHASE) => true,
            nameof(StockMovementType.CONSUMPTION) => false,
            nameof(StockMovementType.RETURN)   => false,
            nameof(StockMovementType.TRANSFER_IN)  => true,
            nameof(StockMovementType.TRANSFER_OUT) => false,
            nameof(StockMovementType.ADJUSTMENT) => isIncrease ?? throw new InvalidOperationException("IsIncrease is required for ADJUSTMENT movements"),
            _ => throw new InvalidOperationException($"Unhandled movement type: {movementType}")
        };

        material.CurrentStock += increases ? quantity : -quantity;
        material.UpdatedAt     = DateTime.UtcNow;

        if (movementType == nameof(StockMovementType.PURCHASE) && unitCost.HasValue)
        {
            material.CostPerUnit = unitCost.Value;
        }

        db.Set<StockMovement>().Add(new StockMovement
        {
            RawMaterialId   = rawMaterialId,
            BranchId        = branchId,
            MovementType    = movementType,
            Quantity        = quantity,
            IsIncrease      = movementType == nameof(StockMovementType.ADJUSTMENT) ? isIncrease : null,
            UnitCost        = movementType == nameof(StockMovementType.PURCHASE) ? unitCost : null,
            ExpiryDate      = movementType == nameof(StockMovementType.PURCHASE) ? expiryDate : null,
            ReferenceType   = referenceType,
            ReferenceId     = referenceId,
            Notes           = notes,
            CreatedByUserId = userId,
            CreatedAt       = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }
}
