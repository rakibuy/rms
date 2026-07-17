using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Notification;
using Uyteck.Application.DTOs.Order;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly INotificationPusher _notificationPusher;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly IWhatsAppService _whatsAppService;
    private readonly ICouponService _couponService;
    private readonly IRawMaterialService _rawMaterialService;
    private readonly IDeliveryService _deliveryService;
    private readonly IPrintJobService _printJobService;
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly ILogger<OrderService> _logger;

    private static readonly string[] ValidOrderTypes    = Enum.GetNames(typeof(OrderType));
    private static readonly string[] ValidOrderStatuses = Enum.GetNames(typeof(OrderStatus));
    private static readonly string[] ValidKitchenStatuses = Enum.GetNames(typeof(KitchenItemStatus));
    private static readonly string[] ValidPaymentMethods =
        { "CASH", "CARD", "BKASH", "NAGAD", "ROCKET", "SSLCOMMERZ", "STRIPE", "PAYPAL", "DUE", "WALLET" };

    public OrderService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        INotificationPusher notificationPusher,
        IEmailService emailService,
        ISmsService smsService,
        IWhatsAppService whatsAppService,
        ICouponService couponService,
        IRawMaterialService rawMaterialService,
        IDeliveryService deliveryService,
        IPrintJobService printJobService,
        IPaymentGatewayService paymentGatewayService,
        ILogger<OrderService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _notificationPusher = notificationPusher;
        _emailService = emailService;
        _smsService = smsService;
        _whatsAppService = whatsAppService;
        _couponService = couponService;
        _rawMaterialService = rawMaterialService;
        _deliveryService = deliveryService;
        _printJobService = printJobService;
        _paymentGatewayService = paymentGatewayService;
        _logger = logger;
    }

    // ────────────────────────────────────────────────────────────────────
    // Reads
    // ────────────────────────────────────────────────────────────────────

    public async Task<OrderDto?> GetByIdAsync(int id)
    {
        var order = await _unitOfWork.Orders.GetByIdWithDetailsAsync(id);
        return order == null ? null : _mapper.Map<OrderDto>(order);
    }

    public async Task<PagedResult<OrderDto>> GetPagedAsync(OrderFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Orders.GetPagedAsync(
            filter.Search, filter.BranchId, filter.Status, filter.PaymentStatus, filter.OrderType,
            filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<OrderDto>
        {
            Items = _mapper.Map<List<OrderDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // Create / update draft (Hold / Resume)
    // ────────────────────────────────────────────────────────────────────

    public async Task<OrderDto> CreateDraftAsync(CreateOrderDto dto, int? userId)
    {
        await ValidateOrderInputAsync(dto);

        var (customerName, customerPhone) = await ResolveCustomerDisplayAsync(dto.CustomerId, dto.CustomerName, dto.CustomerPhone);

        var order = new Order
        {
            OrderNumber         = await GenerateOrderNumberAsync(),
            BranchId            = dto.BranchId,
            TableId             = dto.TableId,
            CustomerId          = dto.CustomerId,
            OrderType           = dto.OrderType,
            Status              = OrderStatus.DRAFT.ToString(),
            CustomerName        = customerName,
            CustomerPhone       = customerPhone,
            DeliveryAddress     = dto.DeliveryAddress,
            DiscountAmount      = dto.DiscountAmount,
            DiscountType        = dto.DiscountType,
            CouponCode          = dto.CouponCode,
            ServiceChargeAmount = dto.ServiceChargeAmount,
            TaxAmount           = dto.TaxAmount,
            VatAmount           = dto.VatAmount,
            TipAmount           = dto.TipAmount,
            RoundOffAmount      = dto.RoundOffAmount,
            PaymentStatus       = PaymentStatus.UNPAID.ToString(),
            Notes               = dto.Notes,
            CreatedByUserId     = userId,
            CreatedAt           = DateTime.UtcNow,
            UpdatedAt           = DateTime.UtcNow,
            IsDeleted           = false
        };

        await _unitOfWork.Orders.AddAsync(order);
        await _unitOfWork.SaveChangesAsync(); // flush to get order.Id

        await ReplaceOrderItemsAsync(order.Id, dto.Items);
        await RecalculateTotalsAsync(order.Id);

        _logger.LogInformation("Order created as draft: {OrderNumber}", order.OrderNumber);

        return await LoadDtoAsync(order.Id);
    }

    public async Task<OrderDto> UpdateDraftAsync(int orderId, UpdateOrderDto dto)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        if (order.Status != OrderStatus.DRAFT.ToString())
        {
            throw new InvalidOperationException("Only draft orders can be resumed/edited this way");
        }

        await ValidateOrderInputAsync(dto);

        var (customerName, customerPhone) = await ResolveCustomerDisplayAsync(dto.CustomerId, dto.CustomerName, dto.CustomerPhone);

        order.BranchId            = dto.BranchId;
        order.TableId             = dto.TableId;
        order.CustomerId          = dto.CustomerId;
        order.OrderType           = dto.OrderType;
        order.CustomerName        = customerName;
        order.CustomerPhone       = customerPhone;
        order.DeliveryAddress     = dto.DeliveryAddress;
        order.DiscountAmount      = dto.DiscountAmount;
        order.DiscountType        = dto.DiscountType;
        order.CouponCode          = dto.CouponCode;
        order.ServiceChargeAmount = dto.ServiceChargeAmount;
        order.TaxAmount           = dto.TaxAmount;
        order.VatAmount           = dto.VatAmount;
        order.TipAmount           = dto.TipAmount;
        order.RoundOffAmount      = dto.RoundOffAmount;
        order.Notes               = dto.Notes;
        order.UpdatedAt           = DateTime.UtcNow;

        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        await ReplaceOrderItemsAsync(orderId, dto.Items);
        await RecalculateTotalsAsync(orderId);

        _logger.LogInformation("Order draft updated (resumed): {OrderId}", orderId);

        return await LoadDtoAsync(orderId);
    }

    // ────────────────────────────────────────────────────────────────────
    // Kitchen lifecycle
    // ────────────────────────────────────────────────────────────────────

    public async Task<OrderDto> SendToKitchenAsync(int orderId)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        if (order.Status != OrderStatus.DRAFT.ToString())
        {
            throw new InvalidOperationException("Only draft orders can be sent to the kitchen");
        }

        var db = _dbContextAccessor.GetDbContext();
        var hasItems = await db.Set<OrderItem>().AnyAsync(oi => oi.OrderId == orderId);
        if (!hasItems)
        {
            throw new InvalidOperationException("Cannot send an empty order to the kitchen");
        }

        order.Status    = OrderStatus.PENDING.ToString();
        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Order sent to kitchen: {OrderId}", orderId);

        // Best-effort recipe-based stock deduction — inventory accuracy must never block kitchen
        // operations, so any failure here is logged and swallowed rather than propagated.
        await DeductRecipeStockAsync(order, db);

        // Best-effort delivery-record creation for DELIVERY-type orders — same safety pattern as the
        // stock deduction above: never let a delivery-setup failure block sending an order to the kitchen.
        await CreateDeliveryIfNeededAsync(order);

        // Best-effort kitchen-ticket print-job audit record — same safety pattern as the hooks above.
        // No real printer hardware exists in this build; this only logs "what would have printed".
        await CreatePrintJobSafelyAsync(PrintDocumentType.KITCHEN_TICKET.ToString(), order);

        await PushOrderUpdatedAsync(order.BranchId, order.Id, "SentToKitchen");

        return await LoadDtoAsync(orderId);
    }

    /// <summary>For DELIVERY-type orders, auto-creates a Delivery row (Status=PENDING, address snapshot,
    /// charge from the Delivery:FlatCharge AppSetting) via IDeliveryService. Never throws — logs a warning
    /// and continues so SendToKitchenAsync always succeeds regardless of delivery-setup issues, mirroring
    /// the DeductRecipeStockAsync safety pattern above.</summary>
    private async Task CreateDeliveryIfNeededAsync(Order order)
    {
        if (order.OrderType != OrderType.DELIVERY.ToString())
        {
            return;
        }

        try
        {
            await _deliveryService.CreateForOrderAsync(order);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Delivery record creation failed for order {OrderId} — order flow unaffected", order.Id);
        }
    }

    /// <summary>For each OrderItem with a MenuItem that has a Recipe, deducts CONSUMPTION stock movements
    /// (Quantity = RecipeIngredient.Quantity * OrderItem.Quantity) via the shared RawMaterialService helper.
    /// MenuItems without a recipe are skipped (not every item is required to have one). Never throws —
    /// logs a warning and continues so SendToKitchenAsync always succeeds regardless of inventory state.</summary>
    private async Task DeductRecipeStockAsync(Order order, Microsoft.EntityFrameworkCore.DbContext db)
    {
        try
        {
            var items = await db.Set<OrderItem>()
                .Where(oi => oi.OrderId == order.Id)
                .Select(oi => new { oi.MenuItemId, oi.Quantity })
                .ToListAsync();

            foreach (var item in items)
            {
                var recipe = await db.Set<Recipe>()
                    .Include(r => r.Ingredients)
                    .FirstOrDefaultAsync(r => r.MenuItemId == item.MenuItemId);

                if (recipe == null || recipe.Ingredients.Count == 0)
                {
                    continue; // many menu items may not have a recipe — that's fine, skip deduction
                }

                foreach (var ingredient in recipe.Ingredients)
                {
                    var quantity = ingredient.Quantity * item.Quantity;
                    if (quantity <= 0) continue;

                    await _rawMaterialService.ApplyStockMovementAsync(
                        ingredient.RawMaterialId, order.BranchId, StockMovementType.CONSUMPTION.ToString(),
                        quantity, isIncrease: null,
                        unitCost: null, expiryDate: null,
                        referenceType: "Order", referenceId: order.Id,
                        notes: $"Auto-consumed for order {order.OrderNumber}", userId: order.CreatedByUserId ?? 0);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Recipe stock deduction failed for order {OrderId} — inventory not adjusted, kitchen flow unaffected", order.Id);
        }
    }

    public async Task<OrderDto> UpdateOrderItemKitchenStatusAsync(int orderId, int orderItemId, string status)
    {
        if (!ValidKitchenStatuses.Contains(status))
        {
            throw new InvalidOperationException($"Kitchen status must be one of: {string.Join(", ", ValidKitchenStatuses)}");
        }

        var db = _dbContextAccessor.GetDbContext();
        var item = await db.Set<OrderItem>().FirstOrDefaultAsync(oi => oi.Id == orderItemId && oi.OrderId == orderId);
        if (item == null)
        {
            throw new KeyNotFoundException($"Order item with ID {orderItemId} not found on order {orderId}");
        }

        item.KitchenStatus = status;
        item.UpdatedAt     = DateTime.UtcNow;

        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        // Bump the order status forward to reflect kitchen progress (never move it backward here).
        var allItems = await db.Set<OrderItem>().Where(oi => oi.OrderId == orderId).ToListAsync();
        var effectiveStatuses = allItems
            .Select(oi => oi.Id == orderItemId ? status : oi.KitchenStatus)
            .ToList();

        if (effectiveStatuses.All(s => s == KitchenItemStatus.READY.ToString()))
        {
            order.Status = OrderStatus.READY.ToString();
        }
        else if (effectiveStatuses.Any(s => s == KitchenItemStatus.COOKING.ToString()) &&
                 order.Status is not (nameof(OrderStatus.READY) or nameof(OrderStatus.DELIVERED) or nameof(OrderStatus.CANCELLED)))
        {
            order.Status = OrderStatus.COOKING.ToString();
        }
        else if (effectiveStatuses.Any(s => s == KitchenItemStatus.ACCEPTED.ToString()) &&
                 order.Status == OrderStatus.PENDING.ToString())
        {
            order.Status = OrderStatus.ACCEPTED.ToString();
        }

        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Order item {OrderItemId} kitchen status → {Status} (order {OrderId})", orderItemId, status, orderId);

        await PushOrderUpdatedAsync(order.BranchId, order.Id, "KitchenItemUpdated");

        return await LoadDtoAsync(orderId);
    }

    public async Task<OrderDto> UpdateOrderStatusAsync(int orderId, string status)
    {
        if (!ValidOrderStatuses.Contains(status))
        {
            throw new InvalidOperationException($"Order status must be one of: {string.Join(", ", ValidOrderStatuses)}");
        }

        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        order.Status    = status;
        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Order {OrderId} status changed to {Status}", orderId, status);

        await PushOrderUpdatedAsync(order.BranchId, order.Id, "StatusChanged");

        return await LoadDtoAsync(orderId);
    }

    // ────────────────────────────────────────────────────────────────────
    // Checkout
    // ────────────────────────────────────────────────────────────────────

    public async Task<OrderDto> CheckoutAsync(int orderId, CheckoutDto dto)
    {
        var paymentMethod = dto.PaymentMethod.ToUpperInvariant();
        if (!ValidPaymentMethods.Contains(paymentMethod))
        {
            throw new InvalidOperationException($"Payment method must be one of: {string.Join(", ", ValidPaymentMethods)}");
        }

        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        if (order.Status == OrderStatus.CANCELLED.ToString())
        {
            throw new InvalidOperationException("A cancelled order cannot be checked out");
        }

        // Gateway payment (BKASH/SSLCOMMERZ/STRIPE/PAYPAL): do NOT mark PAID immediately. Initiate the
        // payment with the gateway and return a redirect URL/reference instead — the order stays exactly
        // as it was (PaymentStatus flips to PENDING only) and everything downstream of a real payment
        // (coupon redemption, loyalty points, table release, receipt) happens once
        // PaymentCallbackController confirms success via IPaymentGatewayService.VerifyPaymentAsync.
        // CASH/CARD/WALLET/DUE fall through unchanged to the original immediate-PAID flow below —
        // this is purely additive, the pre-Phase-13 checkout path is untouched.
        if (_paymentGatewayService.IsGatewaySupported(paymentMethod))
        {
            var initiation = await _paymentGatewayService.InitiatePaymentAsync(order.Id, order.TotalAmount, paymentMethod);
            if (!initiation.Success)
            {
                throw new InvalidOperationException(initiation.Message ?? $"Failed to initiate {paymentMethod} payment");
            }

            order.PaymentMethod = paymentMethod;
            order.PaymentStatus = PaymentStatus.PENDING.ToString();
            order.UpdatedAt     = DateTime.UtcNow;
            await _unitOfWork.Orders.UpdateAsync(order);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Order {OrderId} checkout routed to {Gateway} — awaiting callback confirmation", orderId, paymentMethod);

            var pendingDto = await LoadDtoAsync(orderId);
            pendingDto.PaymentRedirectUrl      = initiation.RedirectUrl;
            pendingDto.PaymentGatewayReference = initiation.GatewayReference;
            return pendingDto;
        }

        // Real coupon validation (replaces the Phase 4 no-op) — applied before totals are finalized.
        CouponRedemption? pendingRedemption = null;
        if (!string.IsNullOrWhiteSpace(order.CouponCode))
        {
            var validation = await _couponService.ValidateAsync(order.CouponCode, order.BranchId, order.SubTotal, order.CustomerId);
            if (!validation.IsValid || validation.Coupon == null)
            {
                throw new InvalidOperationException($"Coupon invalid: {validation.Message}");
            }

            order.DiscountAmount = validation.DiscountAmount;
            order.DiscountType   = DiscountType.FIXED.ToString();

            pendingRedemption = new CouponRedemption
            {
                CouponId        = validation.Coupon.Id,
                OrderId         = order.Id,
                CustomerId      = order.CustomerId,
                DiscountApplied = validation.DiscountAmount,
                RedeemedAt      = DateTime.UtcNow
            };
        }

        // WALLET payment — validate + deduct balance from the linked customer.
        Customer? customer = null;
        if (order.CustomerId.HasValue)
        {
            customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
        }

        if (paymentMethod == "WALLET")
        {
            if (customer == null)
            {
                throw new InvalidOperationException("Wallet payment requires a registered customer on the order");
            }
            if (customer.WalletBalance < order.TotalAmount)
            {
                throw new InvalidOperationException("Insufficient wallet balance");
            }

            customer.WalletBalance -= order.TotalAmount;
            customer.UpdatedAt      = DateTime.UtcNow;
            await _unitOfWork.Customers.UpdateAsync(customer);
        }

        order.PaymentMethod = paymentMethod;
        order.UpdatedAt     = DateTime.UtcNow;
        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        await FinalizePaidOrderAsync(order, customer, pendingRedemption);

        _logger.LogInformation("Order {OrderId} checked out via {PaymentMethod}", orderId, order.PaymentMethod);

        await PushOrderUpdatedAsync(order.BranchId, order.Id, "CheckedOut");

        return await LoadDtoAsync(orderId);
    }

    /// <summary>Called from PaymentCallbackController once IPaymentGatewayService.VerifyPaymentAsync
    /// confirms a gateway payment actually succeeded. Applies the exact same finalization (coupon
    /// redemption, loyalty points, table release, receipt print-job) that CASH/CARD/WALLET checkout
    /// applies immediately — for a gateway order this only happens now, at confirmed-payment time.</summary>
    public async Task<OrderDto> MarkGatewayPaymentPaidAsync(int orderId)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        // Idempotent — a repeated/duplicate callback for an already-paid order is a no-op.
        if (order.PaymentStatus == PaymentStatus.PAID.ToString())
        {
            return await LoadDtoAsync(orderId);
        }

        CouponRedemption? pendingRedemption = null;
        if (!string.IsNullOrWhiteSpace(order.CouponCode))
        {
            var validation = await _couponService.ValidateAsync(order.CouponCode, order.BranchId, order.SubTotal, order.CustomerId);
            if (validation.IsValid && validation.Coupon != null)
            {
                order.DiscountAmount = validation.DiscountAmount;
                order.DiscountType   = DiscountType.FIXED.ToString();

                pendingRedemption = new CouponRedemption
                {
                    CouponId        = validation.Coupon.Id,
                    OrderId         = order.Id,
                    CustomerId      = order.CustomerId,
                    DiscountApplied = validation.DiscountAmount,
                    RedeemedAt      = DateTime.UtcNow
                };
            }
        }

        Customer? customer = null;
        if (order.CustomerId.HasValue)
        {
            customer = await _unitOfWork.Customers.GetByIdAsync(order.CustomerId.Value);
        }

        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        await FinalizePaidOrderAsync(order, customer, pendingRedemption);

        _logger.LogInformation("Order {OrderId} gateway payment confirmed via {PaymentMethod}", orderId, order.PaymentMethod);

        await PushOrderUpdatedAsync(order.BranchId, order.Id, "CheckedOut");

        return await LoadDtoAsync(orderId);
    }

    /// <summary>Shared tail of both the immediate (CASH/CARD/WALLET) checkout path and the gateway
    /// callback confirmation path: marks PaymentStatus=PAID, nudges Status toward DELIVERED, recomputes
    /// totals, persists any pending coupon redemption, awards loyalty, frees the dine-in table, and logs
    /// a best-effort receipt print-job.</summary>
    private async Task FinalizePaidOrderAsync(Order order, Customer? customer, CouponRedemption? pendingRedemption)
    {
        order.PaymentStatus = PaymentStatus.PAID.ToString();
        order.UpdatedAt     = DateTime.UtcNow;

        // Pragmatic POS flow: once paid, move status forward toward DELIVERED unless it's
        // still sitting in the kitchen (kitchen progress owns COOKING/READY until food is out).
        if (order.Status is nameof(OrderStatus.DRAFT) or nameof(OrderStatus.PENDING) or nameof(OrderStatus.READY))
        {
            order.Status = OrderStatus.DELIVERED.ToString();
        }

        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        // Recompute totals now that the coupon discount (if any) has been applied.
        await RecalculateTotalsAsync(order.Id);

        // Persist the coupon redemption + bump UsedCount now that checkout has actually succeeded.
        if (pendingRedemption != null)
        {
            var db = _dbContextAccessor.GetDbContext();
            db.Set<CouponRedemption>().Add(pendingRedemption);

            var coupon = await _unitOfWork.Coupons.GetByIdAsync(pendingRedemption.CouponId);
            if (coupon != null)
            {
                coupon.UsedCount++;
                coupon.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Coupons.UpdateAsync(coupon);
            }

            await _unitOfWork.SaveChangesAsync();
        }

        // Loyalty: award points + recompute membership tier + one-time referral bonus.
        if (customer != null)
        {
            await AwardLoyaltyPointsAsync(customer, order.TotalAmount);
            await MaybeAwardReferralBonusAsync(customer, order.Id);
        }

        // Free up the dine-in table now that the bill is settled.
        if (order.TableId.HasValue)
        {
            var table = await _unitOfWork.Tables.GetByIdAsync(order.TableId.Value);
            if (table != null && table.Status == TableStatus.OCCUPIED.ToString())
            {
                table.Status    = TableStatus.AVAILABLE.ToString();
                table.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Tables.UpdateAsync(table);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        // Best-effort receipt print-job audit record — same safety pattern as the SendToKitchenAsync hooks.
        // No real printer hardware exists in this build; this only logs "what would have printed".
        await CreatePrintJobSafelyAsync(PrintDocumentType.RECEIPT.ToString(), order);
    }

    /// <summary>Creates a PrintJob audit/queue record for the given document type + order, wrapped in
    /// try/catch (log warning, never throw) — same safety pattern as every other best-effort hook in this
    /// class (recipe stock deduction, delivery creation). Print-job bookkeeping must never block the
    /// underlying order flow.</summary>
    private async Task CreatePrintJobSafelyAsync(string documentType, Order order)
    {
        try
        {
            await _printJobService.CreateJobAsync(documentType, "Order", order.Id, order.BranchId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Print job creation failed for order {OrderId} ({DocumentType}) — order flow unaffected", order.Id, documentType);
        }
    }

    // ────────────────────────────────────────────────────────────────────
    // Kitchen Display Screen queue
    // ────────────────────────────────────────────────────────────────────

    public async Task<KitchenQueueDto> GetKitchenQueueAsync(int branchId)
    {
        var activeStatuses = new[]
        {
            OrderStatus.PENDING.ToString(),
            OrderStatus.ACCEPTED.ToString(),
            OrderStatus.COOKING.ToString(),
            OrderStatus.READY.ToString()
        };

        var items = await _unitOfWork.Orders.GetKitchenQueueAsync(branchId, activeStatuses);

        var tickets = items.Select(oi => new KitchenTicketDto
        {
            OrderItemId            = oi.Id,
            OrderId                = oi.OrderId,
            OrderNumber            = oi.Order.OrderNumber,
            OrderType              = oi.Order.OrderType,
            OrderStatus            = oi.Order.Status,
            TableNumber            = oi.Order.Table?.TableNumber,
            MenuItemNameSnapshot   = oi.MenuItemNameSnapshot,
            MenuItemVariantName    = oi.MenuItemVariant?.Name,
            Quantity               = oi.Quantity,
            Notes                  = oi.Notes,
            KitchenStatus          = oi.KitchenStatus,
            Priority               = oi.Priority,
            PreparationTimeMinutes = oi.PreparationTimeMinutes,
            CreatedAt              = oi.CreatedAt,
            Addons                 = oi.OrderItemAddons.Select(a => a.AddonNameSnapshot).ToList()
        }).ToList();

        return new KitchenQueueDto
        {
            New      = tickets.Where(t => t.KitchenStatus == KitchenItemStatus.NEW.ToString()).ToList(),
            Accepted = tickets.Where(t => t.KitchenStatus == KitchenItemStatus.ACCEPTED.ToString()).ToList(),
            Cooking  = tickets.Where(t => t.KitchenStatus == KitchenItemStatus.COOKING.ToString()).ToList(),
            Ready    = tickets.Where(t => t.KitchenStatus == KitchenItemStatus.READY.ToString()).ToList()
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // Delete (cancel)
    // ────────────────────────────────────────────────────────────────────

    public async Task<bool> DeleteAsync(int id)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(id);
        if (order == null) return false;

        order.IsDeleted = true;
        order.Status    = OrderStatus.CANCELLED.ToString();
        order.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Orders.UpdateAsync(order);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Order deleted/cancelled: {OrderId}", id);

        await PushOrderUpdatedAsync(order.BranchId, order.Id, "Cancelled");

        return true;
    }

    // ────────────────────────────────────────────────────────────────────
    // Split / merge bill
    // ────────────────────────────────────────────────────────────────────

    public async Task<OrderDto> SplitBillAsync(int orderId, SplitBillDto dto)
    {
        if (dto.OrderItemIds == null || dto.OrderItemIds.Count == 0)
        {
            throw new InvalidOperationException("Select at least one item to split off");
        }

        var source = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (source == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        var db = _dbContextAccessor.GetDbContext();
        var itemsToMove = await db.Set<OrderItem>()
            .Where(oi => oi.OrderId == orderId && dto.OrderItemIds.Contains(oi.Id))
            .ToListAsync();

        if (itemsToMove.Count == 0)
        {
            throw new InvalidOperationException("None of the selected items belong to this order");
        }

        var newOrder = new Order
        {
            OrderNumber         = await GenerateOrderNumberAsync(),
            BranchId            = source.BranchId,
            TableId             = source.TableId,
            OrderType           = source.OrderType,
            Status              = source.Status,
            CustomerName        = source.CustomerName,
            CustomerPhone       = source.CustomerPhone,
            DeliveryAddress     = source.DeliveryAddress,
            PaymentStatus       = PaymentStatus.UNPAID.ToString(),
            CreatedByUserId     = source.CreatedByUserId,
            CreatedAt           = DateTime.UtcNow,
            UpdatedAt           = DateTime.UtcNow,
            IsDeleted           = false
        };

        await _unitOfWork.Orders.AddAsync(newOrder);
        await _unitOfWork.SaveChangesAsync(); // flush to get newOrder.Id

        foreach (var item in itemsToMove)
        {
            item.OrderId  = newOrder.Id;
            item.UpdatedAt = DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync();

        await RecalculateTotalsAsync(orderId);
        await RecalculateTotalsAsync(newOrder.Id);

        _logger.LogInformation("Order {OrderId} split — {Count} item(s) moved to new order {NewOrderId}", orderId, itemsToMove.Count, newOrder.Id);

        await PushOrderUpdatedAsync(source.BranchId, orderId, "SplitBill");

        return await LoadDtoAsync(newOrder.Id);
    }

    public async Task<OrderDto> MergeBillAsync(int primaryOrderId, MergeBillDto dto)
    {
        if (primaryOrderId == dto.SecondaryOrderId)
        {
            throw new InvalidOperationException("Cannot merge an order into itself");
        }

        var primary = await _unitOfWork.Orders.GetByIdAsync(primaryOrderId);
        if (primary == null)
        {
            throw new KeyNotFoundException($"Order with ID {primaryOrderId} not found");
        }

        var secondary = await _unitOfWork.Orders.GetByIdAsync(dto.SecondaryOrderId);
        if (secondary == null)
        {
            throw new InvalidOperationException("Secondary order was not found");
        }

        if (secondary.BranchId != primary.BranchId)
        {
            throw new InvalidOperationException("Orders must belong to the same branch to be merged");
        }

        var db = _dbContextAccessor.GetDbContext();
        var itemsToMove = await db.Set<OrderItem>()
            .Where(oi => oi.OrderId == dto.SecondaryOrderId)
            .ToListAsync();

        foreach (var item in itemsToMove)
        {
            item.OrderId   = primaryOrderId;
            item.UpdatedAt = DateTime.UtcNow;
        }

        secondary.IsDeleted = true;
        secondary.Status    = OrderStatus.CANCELLED.ToString();
        secondary.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync();

        await RecalculateTotalsAsync(primaryOrderId);

        _logger.LogInformation("Order {SecondaryId} merged into {PrimaryId} — {Count} item(s) moved", dto.SecondaryOrderId, primaryOrderId, itemsToMove.Count);

        await PushOrderUpdatedAsync(primary.BranchId, primaryOrderId, "MergeBill");

        return await LoadDtoAsync(primaryOrderId);
    }

    // ────────────────────────────────────────────────────────────────────
    // Receipt
    // ────────────────────────────────────────────────────────────────────

    public async Task<byte[]> GenerateReceiptPdfAsync(int orderId)
    {
        var order = await _unitOfWork.Orders.GetByIdWithDetailsAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        var db = _dbContextAccessor.GetDbContext();
        var settings = await db.Set<AppSetting>()
            .Where(s => s.Category == "Restaurant" && s.IsDeleted == false)
            .ToDictionaryAsync(s => s.SettingKey, s => s.SettingValue ?? string.Empty);

        string Setting(string key) => settings.TryGetValue(key, out var v) ? v : string.Empty;

        QuestPDF.Settings.License = LicenseType.Community;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A6);
                page.Margin(15);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(Setting("Restaurant:Name") is { Length: > 0 } n ? n : "Restaurant").Bold().FontSize(14);
                    if (!string.IsNullOrWhiteSpace(Setting("Restaurant:Address")))
                        col.Item().AlignCenter().Text(Setting("Restaurant:Address")).FontSize(8);
                    if (!string.IsNullOrWhiteSpace(Setting("Restaurant:Phone")))
                        col.Item().AlignCenter().Text($"Tel: {Setting("Restaurant:Phone")}").FontSize(8);
                    col.Item().PaddingTop(5).LineHorizontal(0.5f);
                });

                page.Content().Column(col =>
                {
                    col.Item().PaddingTop(5).Text($"Order #: {order.OrderNumber}").SemiBold();
                    col.Item().Text($"Date: {order.CreatedAt:yyyy-MM-dd HH:mm}");
                    col.Item().Text($"Type: {order.OrderType}" + (order.Table != null ? $"  Table: {order.Table.TableNumber}" : ""));
                    if (!string.IsNullOrWhiteSpace(order.CustomerName))
                        col.Item().Text($"Customer: {order.CustomerName}");

                    col.Item().PaddingTop(5).LineHorizontal(0.5f);

                    foreach (var item in order.OrderItems)
                    {
                        col.Item().PaddingTop(3).Row(row =>
                        {
                            row.RelativeItem(3).Text($"{item.Quantity} x {item.MenuItemNameSnapshot}" +
                                (item.MenuItemVariant != null ? $" ({item.MenuItemVariant.Name})" : ""));
                            row.RelativeItem(1).AlignRight().Text(item.LineTotal.ToString("0.00"));
                        });

                        foreach (var addon in item.OrderItemAddons)
                        {
                            col.Item().PaddingLeft(10).Text($"+ {addon.AddonNameSnapshot}").FontSize(7.5f);
                        }

                        if (!string.IsNullOrWhiteSpace(item.Notes))
                        {
                            col.Item().PaddingLeft(10).Text($"Note: {item.Notes}").FontSize(7.5f).Italic();
                        }
                    }

                    col.Item().PaddingTop(5).LineHorizontal(0.5f);

                    void TotalRow(string label, decimal value, bool bold = false)
                    {
                        col.Item().Row(row =>
                        {
                            var text = row.RelativeItem(3).Text(label);
                            var val  = row.RelativeItem(1).AlignRight().Text(value.ToString("0.00"));
                            if (bold) { text.Bold(); val.Bold(); }
                        });
                    }

                    TotalRow("Sub Total", order.SubTotal);
                    if (order.DiscountAmount > 0) TotalRow("Discount", -order.DiscountAmount);
                    if (order.ServiceChargeAmount > 0) TotalRow("Service Charge", order.ServiceChargeAmount);
                    if (order.TaxAmount > 0) TotalRow("Tax", order.TaxAmount);
                    if (order.VatAmount > 0) TotalRow("VAT", order.VatAmount);
                    if (order.TipAmount > 0) TotalRow("Tip", order.TipAmount);
                    if (order.RoundOffAmount != 0) TotalRow("Round Off", order.RoundOffAmount);

                    col.Item().PaddingTop(3).LineHorizontal(0.5f);
                    TotalRow("TOTAL", order.TotalAmount, bold: true);

                    col.Item().PaddingTop(5).Text($"Payment: {order.PaymentMethod ?? "-"} ({order.PaymentStatus})");
                });

                page.Footer().AlignCenter().PaddingTop(8).Text("Thank you for dining with us!").FontSize(8).Italic();
            });
        });

        return doc.GeneratePdf();
    }

    public async Task SendReceiptAsync(int orderId, SendReceiptDto dto)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with ID {orderId} not found");
        }

        var channel = dto.Channel.ToLowerInvariant();

        switch (channel)
        {
            case "email":
            {
                var to = dto.Destination ?? throw new InvalidOperationException("An email address is required");
                var subject = $"Your receipt — Order {order.OrderNumber}";
                var body = $"<p>Thank you for your order <b>{order.OrderNumber}</b>.</p>" +
                           $"<p>Total: {order.TotalAmount:0.00}</p>";
                await _emailService.SendGenericEmailAsync(to, subject, body);
                break;
            }
            case "sms":
            {
                var to = dto.Destination ?? order.CustomerPhone
                    ?? throw new InvalidOperationException("A phone number is required");
                await _smsService.SendAsync(to, $"Thank you! Order {order.OrderNumber} total: {order.TotalAmount:0.00}");
                break;
            }
            case "whatsapp":
            {
                var to = dto.Destination ?? order.CustomerPhone
                    ?? throw new InvalidOperationException("A phone number is required");
                await _whatsAppService.SendMessageAsync(to, $"Thank you! Order {order.OrderNumber} total: {order.TotalAmount:0.00}");
                break;
            }
            default:
                throw new InvalidOperationException("Channel must be one of: email, sms, whatsapp");
        }

        _logger.LogInformation("Receipt for order {OrderId} sent via {Channel}", orderId, channel);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task<string> GenerateOrderNumberAsync()
    {
        var seq = await _unitOfWork.Orders.GetNextOrderSequenceAsync();
        return $"ORD-{seq:D6}";
    }

    private async Task ValidateOrderInputAsync(CreateOrderDto dto)
    {
        if (!ValidOrderTypes.Contains(dto.OrderType))
        {
            throw new InvalidOperationException($"Order type must be one of: {string.Join(", ", ValidOrderTypes)}");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        if (dto.TableId.HasValue)
        {
            var table = await _unitOfWork.Tables.GetByIdAsync(dto.TableId.Value);
            if (table == null)
            {
                throw new InvalidOperationException("Selected table was not found");
            }
            if (table.BranchId != dto.BranchId)
            {
                throw new InvalidOperationException("Selected table does not belong to the selected branch");
            }
        }

        if (dto.DiscountType != null && !Enum.GetNames(typeof(DiscountType)).Contains(dto.DiscountType))
        {
            throw new InvalidOperationException("Discount type must be PERCENT or FIXED");
        }

        if (dto.CustomerId.HasValue)
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(dto.CustomerId.Value);
            if (customer == null)
            {
                throw new InvalidOperationException("Selected customer was not found");
            }
        }
    }

    /// <summary>When CustomerId is set, auto-fills CustomerName/CustomerPhone from the Customer record
    /// (registered customers still get the walk-in fields populated for display/receipt convenience).
    /// Falls back to whatever the client sent when CustomerId is null (walk-in).</summary>
    private async Task<(string? Name, string? Phone)> ResolveCustomerDisplayAsync(int? customerId, string? fallbackName, string? fallbackPhone)
    {
        if (!customerId.HasValue) return (fallbackName, fallbackPhone);

        var customer = await _unitOfWork.Customers.GetByIdAsync(customerId.Value);
        return customer == null ? (fallbackName, fallbackPhone) : (customer.Name, customer.Phone);
    }

    /// <summary>Replaces all OrderItem/OrderItemAddon rows for an order with the submitted list —
    /// recomputing every money field server-side from current MenuItem/MenuItemVariant/Addon prices.</summary>
    private async Task ReplaceOrderItemsAsync(int orderId, List<OrderItemInputDto> items)
    {
        var db = _dbContextAccessor.GetDbContext();

        var existing = await db.Set<OrderItem>()
            .Include(oi => oi.OrderItemAddons)
            .Where(oi => oi.OrderId == orderId)
            .ToListAsync();

        if (existing.Count > 0)
        {
            foreach (var oi in existing)
            {
                db.Set<OrderItemAddon>().RemoveRange(oi.OrderItemAddons);
            }
            db.Set<OrderItem>().RemoveRange(existing);
            await db.SaveChangesAsync();
        }

        if (items == null || items.Count == 0) return;

        foreach (var input in items)
        {
            if (input.Quantity < 1)
            {
                throw new InvalidOperationException("Item quantity must be at least 1");
            }

            var menuItem = await db.Set<MenuItem>()
                .FirstOrDefaultAsync(m => m.Id == input.MenuItemId && m.IsDeleted == false);
            if (menuItem == null)
            {
                throw new InvalidOperationException($"Menu item {input.MenuItemId} was not found");
            }

            decimal unitPrice = menuItem.Price;
            string? variantName = null;

            if (input.MenuItemVariantId.HasValue)
            {
                var variant = await db.Set<MenuItemVariant>()
                    .FirstOrDefaultAsync(v => v.Id == input.MenuItemVariantId.Value && v.MenuItemId == input.MenuItemId);
                if (variant == null)
                {
                    throw new InvalidOperationException($"Variant {input.MenuItemVariantId} was not found for menu item {input.MenuItemId}");
                }
                unitPrice   = variant.Price;
                variantName = variant.Name;
            }

            var priority = string.IsNullOrWhiteSpace(input.Priority) ? ItemPriority.NORMAL.ToString() : input.Priority;
            if (!Enum.GetNames(typeof(ItemPriority)).Contains(priority))
            {
                throw new InvalidOperationException($"Priority must be one of: {string.Join(", ", Enum.GetNames(typeof(ItemPriority)))}");
            }

            var addonIds = (input.AddonIds ?? new List<int>()).Distinct().ToList();
            var addons = addonIds.Count == 0
                ? new List<Addon>()
                : await db.Set<Addon>().Where(a => addonIds.Contains(a.Id) && a.IsActive && a.IsDeleted == false).ToListAsync();

            if (addons.Count != addonIds.Count)
            {
                throw new InvalidOperationException("One or more selected addons were not found");
            }

            var addonsTotal = addons.Sum(a => a.ExtraPrice);
            var lineTotal   = (unitPrice + addonsTotal) * input.Quantity;

            var orderItem = new OrderItem
            {
                OrderId              = orderId,
                MenuItemId           = menuItem.Id,
                MenuItemVariantId    = input.MenuItemVariantId,
                MenuItemNameSnapshot = menuItem.Name,
                Quantity             = input.Quantity,
                UnitPrice            = unitPrice,
                LineTotal            = lineTotal,
                Notes                = input.Notes,
                KitchenStatus        = KitchenItemStatus.NEW.ToString(),
                Priority             = priority,
                CreatedAt            = DateTime.UtcNow,
                UpdatedAt            = DateTime.UtcNow
            };

            db.Set<OrderItem>().Add(orderItem);
            await db.SaveChangesAsync(); // flush to get orderItem.Id

            foreach (var addon in addons)
            {
                db.Set<OrderItemAddon>().Add(new OrderItemAddon
                {
                    OrderItemId        = orderItem.Id,
                    AddonId            = addon.Id,
                    AddonNameSnapshot  = addon.Name,
                    ExtraPriceSnapshot = addon.ExtraPrice
                });
            }
        }

        await db.SaveChangesAsync();
    }

    /// <summary>Sums item LineTotals into SubTotal, applies discount/charges/round-off, produces TotalAmount.
    /// Call after any mutation that touches items/discount/charges.</summary>
    private async Task RecalculateTotalsAsync(int orderId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var order = await db.Set<Order>().FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return;

        var subTotal = await db.Set<OrderItem>()
            .Where(oi => oi.OrderId == orderId)
            .SumAsync(oi => (decimal?)oi.LineTotal) ?? 0m;

        order.SubTotal = subTotal;

        var discount = order.DiscountType == DiscountType.PERCENT.ToString()
            ? Math.Round(subTotal * (order.DiscountAmount / 100m), 2)
            : order.DiscountType == DiscountType.FIXED.ToString()
                ? order.DiscountAmount
                : 0m;

        // Never let discount exceed the subtotal.
        discount = Math.Min(discount, subTotal);

        var total = subTotal - discount
                    + order.ServiceChargeAmount
                    + order.TaxAmount
                    + order.VatAmount
                    + order.TipAmount
                    + order.RoundOffAmount;

        order.TotalAmount = Math.Max(0, Math.Round(total, 2));
        order.UpdatedAt   = DateTime.UtcNow;

        await db.SaveChangesAsync();
    }

    private async Task<OrderDto> LoadDtoAsync(int orderId)
    {
        var reloaded = await _unitOfWork.Orders.GetByIdWithDetailsAsync(orderId);
        return _mapper.Map<OrderDto>(reloaded);
    }

    // ────────────────────────────────────────────────────────────────────
    // Loyalty — points earn, membership tier recompute, referral bonus
    // ────────────────────────────────────────────────────────────────────

    private async Task<string?> GetLoyaltySettingAsync(string key)
    {
        var db = _dbContextAccessor.GetDbContext();
        return await db.Set<AppSetting>()
            .Where(s => s.Category == "Loyalty" && s.SettingKey == key && s.IsDeleted == false)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync();
    }

    /// <summary>Awards points using Loyalty:PointsPerCurrencyUnit (points earned per 100 currency units spent,
    /// default "1") and recomputes the customer's MembershipLevel from MembershipLevel.MinPointsRequired thresholds.</summary>
    private async Task AwardLoyaltyPointsAsync(Customer customer, decimal amountSpent)
    {
        var rateSetting = await GetLoyaltySettingAsync("Loyalty:PointsPerCurrencyUnit");
        var pointsPerHundred = decimal.TryParse(rateSetting, out var r) ? r : 1m;

        var pointsEarned = (int)Math.Floor(amountSpent / 100m * pointsPerHundred);
        if (pointsEarned > 0)
        {
            customer.LoyaltyPoints += pointsEarned;
        }

        var levels = await _unitOfWork.MembershipLevels.GetAllOrderedAsync();
        var eligible = levels
            .Where(l => l.IsActive && customer.LoyaltyPoints >= l.MinPointsRequired)
            .OrderByDescending(l => l.MinPointsRequired)
            .FirstOrDefault();

        if (eligible != null && customer.MembershipLevelId != eligible.Id)
        {
            customer.MembershipLevelId = eligible.Id;
        }

        customer.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        if (pointsEarned > 0)
        {
            _logger.LogInformation("Customer {CustomerId} earned {Points} loyalty points", customer.Id, pointsEarned);
        }
    }

    /// <summary>If the customer was referred AND this is their first-ever PAID order, awards a flat bonus
    /// (Loyalty:ReferralBonusPoints, default "50") to the referrer.</summary>
    private async Task MaybeAwardReferralBonusAsync(Customer customer, int currentOrderId)
    {
        if (!customer.ReferredByCustomerId.HasValue) return;

        var db = _dbContextAccessor.GetDbContext();
        var priorPaidOrderExists = await db.Set<Order>()
            .AnyAsync(o => o.CustomerId == customer.Id
                        && o.IsDeleted == false
                        && o.PaymentStatus == PaymentStatus.PAID.ToString()
                        && o.Id != currentOrderId);

        if (priorPaidOrderExists) return; // not their first paid order

        var referrer = await _unitOfWork.Customers.GetByIdAsync(customer.ReferredByCustomerId.Value);
        if (referrer == null) return;

        var bonusSetting = await GetLoyaltySettingAsync("Loyalty:ReferralBonusPoints");
        var bonusPoints = int.TryParse(bonusSetting, out var b) ? b : 50;

        if (bonusPoints > 0)
        {
            referrer.LoyaltyPoints += bonusPoints;
            referrer.UpdatedAt      = DateTime.UtcNow;
            await _unitOfWork.Customers.UpdateAsync(referrer);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Referrer {ReferrerId} awarded {Bonus} referral bonus points for referring customer {CustomerId}",
                referrer.Id, bonusPoints, customer.Id);
        }
    }

    /// <summary>Broadcasts a lightweight "OrderUpdated" event so connected KDS/POS/Orders screens can refetch.
    /// Reuses the existing NotificationHub pipeline — no new hub. Uses PushToAllAsync since the hub currently
    /// only supports per-user groups or all-clients; branch/order id travel in the payload for client-side filtering.</summary>
    private async Task PushOrderUpdatedAsync(int branchId, int orderId, string eventType)
    {
        try
        {
            await _notificationPusher.PushToAllAsync(new NotificationDto
            {
                Title            = "OrderUpdated",
                Message          = $"{eventType}:{branchId}:{orderId}",
                NotificationType = "INFO",
                ActionUrl        = "/kds",
                Icon             = "pi-bell",
                IsRead           = false,
                CreatedAt        = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            // Real-time push is best-effort — never let a SignalR hiccup fail the underlying order mutation.
            _logger.LogWarning(ex, "Failed to push OrderUpdated notification for order {OrderId}", orderId);
        }
    }
}
