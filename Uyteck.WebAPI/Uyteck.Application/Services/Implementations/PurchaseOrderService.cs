using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PurchaseOrder;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IRawMaterialService _rawMaterialService;
    private readonly IMapper _mapper;
    private readonly ILogger<PurchaseOrderService> _logger;

    public PurchaseOrderService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IRawMaterialService rawMaterialService,
        IMapper mapper,
        ILogger<PurchaseOrderService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _rawMaterialService = rawMaterialService;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<PurchaseOrderDto?> GetByIdAsync(int id)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(id);
        return order == null ? null : _mapper.Map<PurchaseOrderDto>(order);
    }

    public async Task<PagedResult<PurchaseOrderDto>> GetPagedAsync(PurchaseOrderFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.PurchaseOrders.GetPagedAsync(
            filter.Search, filter.BranchId, filter.SupplierId, filter.Status,
            filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<PurchaseOrderDto>
        {
            Items = _mapper.Map<List<PurchaseOrderDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto, int userId)
    {
        if (dto.Items == null || dto.Items.Count == 0)
        {
            throw new InvalidOperationException("At least one item is required");
        }

        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(dto.SupplierId);
        if (supplier == null)
        {
            throw new InvalidOperationException("Selected supplier was not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        var db = _dbContextAccessor.GetDbContext();
        var rawMaterialIds = dto.Items.Select(i => i.RawMaterialId).Distinct().ToList();
        var foundCount = await db.Set<RawMaterial>()
            .Where(r => rawMaterialIds.Contains(r.Id) && r.IsDeleted == false)
            .CountAsync();
        if (foundCount != rawMaterialIds.Count)
        {
            throw new InvalidOperationException("One or more selected raw materials were not found");
        }

        var order = new PurchaseOrder
        {
            PurchaseOrderNumber  = await GeneratePurchaseOrderNumberAsync(),
            SupplierId           = dto.SupplierId,
            BranchId             = dto.BranchId,
            Status               = PurchaseOrderStatus.DRAFT.ToString(),
            OrderDate            = dto.OrderDate,
            ExpectedDeliveryDate = dto.ExpectedDeliveryDate,
            PaymentStatus        = PaymentStatus.UNPAID.ToString(),
            PaidAmount           = 0,
            Notes                = dto.Notes,
            CreatedByUserId      = userId,
            CreatedAt            = DateTime.UtcNow,
            UpdatedAt            = DateTime.UtcNow,
            IsDeleted            = false
        };

        await _unitOfWork.PurchaseOrders.AddAsync(order);
        await _unitOfWork.SaveChangesAsync(); // flush to get order.Id

        decimal total = 0;
        foreach (var line in dto.Items)
        {
            var lineTotal = line.QuantityOrdered * line.UnitCost;
            total += lineTotal;

            db.Set<PurchaseOrderItem>().Add(new PurchaseOrderItem
            {
                PurchaseOrderId  = order.Id,
                RawMaterialId    = line.RawMaterialId,
                QuantityOrdered  = line.QuantityOrdered,
                QuantityReceived = 0,
                UnitCost         = line.UnitCost,
                LineTotal        = lineTotal
            });
        }

        order.TotalAmount = total;
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Purchase order created: {Number}", order.PurchaseOrderNumber);

        var created = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(order.Id);
        return _mapper.Map<PurchaseOrderDto>(created);
    }

    public async Task<PurchaseOrderDto> SubmitAsync(int id)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdAsync(id);
        if (order == null)
        {
            throw new KeyNotFoundException($"Purchase order with ID {id} not found");
        }

        if (order.Status != PurchaseOrderStatus.DRAFT.ToString())
        {
            throw new InvalidOperationException("Only draft purchase orders can be submitted");
        }

        order.Status    = PurchaseOrderStatus.ORDERED.ToString();
        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.PurchaseOrders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Purchase order submitted: {Id}", id);

        var updated = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(id);
        return _mapper.Map<PurchaseOrderDto>(updated);
    }

    public async Task<PurchaseOrderDto> ReceiveGoodsAsync(int id, ReceiveGoodsDto dto, int userId)
    {
        if (dto.Items == null || dto.Items.Count == 0)
        {
            throw new InvalidOperationException("At least one received item is required");
        }

        var order = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(id);
        if (order == null)
        {
            throw new KeyNotFoundException($"Purchase order with ID {id} not found");
        }

        if (order.Status is not (nameof(PurchaseOrderStatus.ORDERED) or nameof(PurchaseOrderStatus.PARTIALLY_RECEIVED)))
        {
            throw new InvalidOperationException("Only ordered or partially received purchase orders can receive goods");
        }

        var db = _dbContextAccessor.GetDbContext();

        foreach (var receiveLine in dto.Items)
        {
            var item = order.Items.FirstOrDefault(i => i.Id == receiveLine.PurchaseOrderItemId);
            if (item == null)
            {
                throw new InvalidOperationException($"Purchase order item {receiveLine.PurchaseOrderItemId} does not belong to this order");
            }

            if (receiveLine.QuantityReceived <= 0)
            {
                throw new InvalidOperationException("Quantity received must be greater than zero");
            }

            var remaining = item.QuantityOrdered - item.QuantityReceived;
            if (receiveLine.QuantityReceived > remaining)
            {
                throw new InvalidOperationException(
                    $"Cannot receive {receiveLine.QuantityReceived} for raw material {item.RawMaterialId} — only {remaining} remaining on this line");
            }

            item.QuantityReceived += receiveLine.QuantityReceived;

            // Writes the StockMovement + increases RawMaterial.CurrentStock + updates CostPerUnit.
            await _rawMaterialService.ApplyStockMovementAsync(
                item.RawMaterialId, order.BranchId, StockMovementType.PURCHASE.ToString(),
                receiveLine.QuantityReceived, isIncrease: null,
                unitCost: item.UnitCost, expiryDate: receiveLine.ExpiryDate,
                referenceType: "PurchaseOrder", referenceId: order.Id,
                notes: $"Goods received for {order.PurchaseOrderNumber}", userId: userId);
        }

        // order.Items is already tracked and was mutated in-place above, so this reflects the latest state.
        var fullyReceived = order.Items.All(i => i.QuantityReceived >= i.QuantityOrdered);
        var partiallyReceived = order.Items.Any(i => i.QuantityReceived > 0);

        order.Status = fullyReceived
            ? PurchaseOrderStatus.RECEIVED.ToString()
            : partiallyReceived
                ? PurchaseOrderStatus.PARTIALLY_RECEIVED.ToString()
                : order.Status;
        order.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.PurchaseOrders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Goods received for purchase order {Id} — status now {Status}", id, order.Status);

        var updated = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(id);
        return _mapper.Map<PurchaseOrderDto>(updated);
    }

    public async Task<PurchaseOrderDto> RecordPaymentAsync(int id, RecordPurchasePaymentDto dto)
    {
        if (dto.Amount <= 0)
        {
            throw new InvalidOperationException("Payment amount must be greater than zero");
        }

        var order = await _unitOfWork.PurchaseOrders.GetByIdAsync(id);
        if (order == null)
        {
            throw new KeyNotFoundException($"Purchase order with ID {id} not found");
        }

        if (order.Status == PurchaseOrderStatus.CANCELLED.ToString())
        {
            throw new InvalidOperationException("Cannot record payment on a cancelled purchase order");
        }

        var due = order.TotalAmount - order.PaidAmount;
        if (dto.Amount > due)
        {
            throw new InvalidOperationException($"Payment amount exceeds the due amount ({due:0.00})");
        }

        order.PaidAmount += dto.Amount;
        order.PaymentStatus = order.PaidAmount >= order.TotalAmount
            ? PaymentStatus.PAID.ToString()
            : PaymentStatus.PARTIALLY_PAID.ToString();
        order.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.PurchaseOrders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Payment of {Amount} recorded for purchase order {Id}", dto.Amount, id);

        var updated = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(id);
        return _mapper.Map<PurchaseOrderDto>(updated);
    }

    public async Task<PurchaseOrderDto> CancelAsync(int id)
    {
        var order = await _unitOfWork.PurchaseOrders.GetByIdAsync(id);
        if (order == null)
        {
            throw new KeyNotFoundException($"Purchase order with ID {id} not found");
        }

        if (order.Status is nameof(PurchaseOrderStatus.RECEIVED) or nameof(PurchaseOrderStatus.PARTIALLY_RECEIVED))
        {
            throw new InvalidOperationException("Cannot cancel a purchase order that has already received goods");
        }

        order.Status    = PurchaseOrderStatus.CANCELLED.ToString();
        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.PurchaseOrders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Purchase order cancelled: {Id}", id);

        var updated = await _unitOfWork.PurchaseOrders.GetByIdWithDetailsAsync(id);
        return _mapper.Map<PurchaseOrderDto>(updated);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task<string> GeneratePurchaseOrderNumberAsync()
    {
        var seq = await _unitOfWork.PurchaseOrders.GetNextPurchaseOrderSequenceAsync();
        return $"PO-{seq:D6}";
    }
}
