using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.PurchaseReturn;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>No dedicated repository exists for PurchaseReturn — it's a simple append-mostly table with no
/// bespoke queries, so this service uses the generic IUnitOfWork.Repository&lt;T&gt;() directly.</summary>
public class PurchaseReturnService : IPurchaseReturnService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IRawMaterialService _rawMaterialService;
    private readonly IMapper _mapper;
    private readonly ILogger<PurchaseReturnService> _logger;

    public PurchaseReturnService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IRawMaterialService rawMaterialService,
        IMapper mapper,
        ILogger<PurchaseReturnService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _rawMaterialService = rawMaterialService;
        _mapper = mapper;
        _logger = logger;
    }

    private IQueryable<PurchaseReturn> DetailsQuery(Microsoft.EntityFrameworkCore.DbContext db) =>
        db.Set<PurchaseReturn>()
            .Include(r => r.PurchaseOrder)
            .Include(r => r.RawMaterial);

    public async Task<PurchaseReturnDto?> GetByIdAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var entity = await DetailsQuery(db).FirstOrDefaultAsync(r => r.Id == id);
        return entity == null ? null : _mapper.Map<PurchaseReturnDto>(entity);
    }

    public async Task<List<PurchaseReturnDto>> GetByPurchaseOrderIdAsync(int purchaseOrderId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var entities = await DetailsQuery(db)
            .Where(r => r.PurchaseOrderId == purchaseOrderId)
            .OrderByDescending(r => r.ReturnDate)
            .ToListAsync();

        return _mapper.Map<List<PurchaseReturnDto>>(entities);
    }

    public async Task<PurchaseReturnDto> CreateAsync(CreatePurchaseReturnDto dto, int userId)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(dto.PurchaseOrderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Purchase order with ID {dto.PurchaseOrderId} not found");
        }

        var item = order.Items.FirstOrDefault(i => i.RawMaterialId == dto.RawMaterialId);
        if (item == null)
        {
            throw new InvalidOperationException("This raw material was not part of the purchase order");
        }

        // Validate the return quantity against what was actually received, minus what's already been
        // returned for that raw material on this order.
        var db = _dbContextAccessor.GetDbContext();
        var alreadyReturned = await db.Set<PurchaseReturn>()
            .Where(r => r.PurchaseOrderId == dto.PurchaseOrderId && r.RawMaterialId == dto.RawMaterialId)
            .SumAsync(r => (decimal?)r.Quantity) ?? 0;

        var returnable = item.QuantityReceived - alreadyReturned;
        if (dto.Quantity > returnable)
        {
            throw new InvalidOperationException(
                $"Cannot return {dto.Quantity} — only {returnable} of this raw material is available to return on this order");
        }

        var purchaseReturn = new PurchaseReturn
        {
            PurchaseOrderId = dto.PurchaseOrderId,
            RawMaterialId   = dto.RawMaterialId,
            Quantity        = dto.Quantity,
            Reason          = dto.Reason,
            RefundAmount    = dto.RefundAmount,
            ReturnDate      = DateTime.UtcNow,
            CreatedByUserId = userId
        };

        db.Set<PurchaseReturn>().Add(purchaseReturn);
        await db.SaveChangesAsync();

        // Writes the StockMovement + decreases RawMaterial.CurrentStock.
        await _rawMaterialService.ApplyStockMovementAsync(
            dto.RawMaterialId, order.BranchId, StockMovementType.RETURN.ToString(),
            dto.Quantity, isIncrease: null,
            unitCost: null, expiryDate: null,
            referenceType: "PurchaseReturn", referenceId: purchaseReturn.Id,
            notes: dto.Reason, userId: userId);

        _logger.LogInformation("Purchase return recorded for order {OrderId}, raw material {RawMaterialId}: {Quantity}",
            dto.PurchaseOrderId, dto.RawMaterialId, dto.Quantity);

        var created = await DetailsQuery(db).FirstOrDefaultAsync(r => r.Id == purchaseReturn.Id);
        return _mapper.Map<PurchaseReturnDto>(created);
    }
}
