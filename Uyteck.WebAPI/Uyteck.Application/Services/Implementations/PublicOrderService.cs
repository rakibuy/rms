using Uyteck.Application.DTOs.Order;
using Uyteck.Application.DTOs.Public;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Backs the unauthenticated, rate-limited PublicOrderController. Delegates all real order logic
/// (price recomputation, item/addon validation, kitchen-queue insertion) to the existing IOrderService —
/// this class only adapts the narrower public input shape and enforces public-flow-specific rules
/// (OrderType restricted to DINE_IN/TAKEAWAY, TableId required for DINE_IN).</summary>
public class PublicOrderService : IPublicOrderService
{
    private static readonly string[] AllowedPublicOrderTypes = { "DINE_IN", "TAKEAWAY" };

    private readonly IOrderService _orderService;
    private readonly IUnitOfWork _unitOfWork;

    public PublicOrderService(IOrderService orderService, IUnitOfWork unitOfWork)
    {
        _orderService = orderService;
        _unitOfWork = unitOfWork;
    }

    public async Task<PublicOrderConfirmationDto> PlaceOrderAsync(PlacePublicOrderDto dto)
    {
        var orderType = (dto.OrderType ?? "DINE_IN").ToUpperInvariant();
        if (!AllowedPublicOrderTypes.Contains(orderType))
        {
            throw new InvalidOperationException("Order type must be one of: DINE_IN, TAKEAWAY");
        }

        if (orderType == "DINE_IN" && !dto.TableId.HasValue)
        {
            throw new InvalidOperationException("Table is required for a dine-in order");
        }

        if (dto.Items == null || dto.Items.Count == 0)
        {
            throw new InvalidOperationException("Order must contain at least one item");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null || !branch.IsActive)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        if (dto.TableId.HasValue)
        {
            var table = await _unitOfWork.Tables.GetByIdAsync(dto.TableId.Value);
            if (table == null || table.BranchId != dto.BranchId)
            {
                throw new InvalidOperationException("Selected table does not belong to the selected branch");
            }
        }

        var createDto = new CreateOrderDto
        {
            BranchId = dto.BranchId,
            TableId = dto.TableId,
            OrderType = orderType,
            CustomerName = dto.CustomerName,
            CustomerPhone = dto.CustomerPhone,
            CouponCode = dto.CouponCode,
            Items = dto.Items.Select(i => new OrderItemInputDto
            {
                MenuItemId = i.MenuItemId,
                MenuItemVariantId = i.MenuItemVariantId,
                Quantity = i.Quantity,
                AddonIds = i.AddonIds,
                Notes = i.Notes
            }).ToList()
        };

        // userId: null — this is the anonymous/public channel; CreatedByUserId stays null on the Order row.
        var created = await _orderService.CreateDraftAsync(createDto, userId: null);

        // A public order goes straight to the kitchen — there is no cashier reviewing/holding it.
        var sent = await _orderService.SendToKitchenAsync(created.Id);

        return new PublicOrderConfirmationDto
        {
            Id = sent.Id,
            OrderNumber = sent.OrderNumber,
            Status = sent.Status,
            TotalAmount = sent.TotalAmount
        };
    }

    public async Task<PublicOrderStatusDto?> GetStatusAsync(int orderId)
    {
        var order = await _orderService.GetByIdAsync(orderId);
        if (order == null)
        {
            return null;
        }

        return new PublicOrderStatusDto
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status,
            PaymentStatus = order.PaymentStatus,
            TotalAmount = order.TotalAmount,
            Items = order.Items.Select(i => new PublicOrderStatusItemDto
            {
                Name = i.MenuItemNameSnapshot,
                Quantity = i.Quantity,
                KitchenStatus = i.KitchenStatus
            }).ToList()
        };
    }
}
