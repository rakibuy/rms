public enum MenuType
{
    PARENT,
    CHILD,
    EXTERNAL
}

public enum PermissionType
{
    CREATE,
    READ,
    UPDATE,
    DELETE,
    APPROVE,
    EXPORT,
    IMPORT,
    PRINT,
    SHARE,
    PUBLISH,
    ARCHIVE,
    RESTORE,
    VIEW_REPORTS,
    DOWNLOAD,
    ASSIGN
}

public enum MenuItemAvailability
{
    AVAILABLE,
    OUT_OF_STOCK,
    HIDDEN
}

public enum TableStatus
{
    AVAILABLE,
    RESERVED,
    OCCUPIED,
    CLEANING
}

public enum ReservationStatus
{
    PENDING,
    CONFIRMED,
    ARRIVED,
    CANCELLED,
    NO_SHOW
}

public enum OrderType
{
    DINE_IN,
    TAKEAWAY,
    DELIVERY
}

public enum OrderStatus
{
    DRAFT,
    PENDING,
    ACCEPTED,
    COOKING,
    READY,
    DELIVERED,
    CANCELLED
}

public enum KitchenItemStatus
{
    NEW,
    ACCEPTED,
    COOKING,
    READY
}

public enum ItemPriority
{
    NORMAL,
    HIGH,
    URGENT
}

public enum PaymentStatus
{
    UNPAID,
    PARTIALLY_PAID,
    PAID,
    REFUNDED,
    /// <summary>Gateway payment (BKASH/SSLCOMMERZ/STRIPE/PAYPAL) initiated but not yet confirmed by the
    /// gateway callback/webhook. Added in Phase 13 — additive, existing code only ever compares against
    /// UNPAID/PAID so this new value is safe to introduce.</summary>
    PENDING
}

public enum DiscountType
{
    PERCENT,
    FIXED
}

public enum PromotionType
{
    STANDARD,
    BOGO,
    HAPPY_HOUR,
    FESTIVAL
}

public enum StockMovementType
{
    OPENING,
    PURCHASE,
    CONSUMPTION,
    ADJUSTMENT,
    RETURN,
    TRANSFER_OUT,
    TRANSFER_IN
}

public enum PurchaseOrderStatus
{
    DRAFT,
    ORDERED,
    PARTIALLY_RECEIVED,
    RECEIVED,
    CANCELLED
}

public enum DeliveryPersonStatus
{
    AVAILABLE,
    ON_DELIVERY,
    OFF_DUTY
}

public enum DeliveryStatus
{
    PENDING,
    ASSIGNED,
    PICKED_UP,
    ON_THE_WAY,
    DELIVERED,
    FAILED
}

public enum AttendanceStatus
{
    PRESENT,
    ABSENT,
    LATE,
    HALF_DAY,
    ON_LEAVE
}

public enum LeaveType
{
    SICK,
    CASUAL,
    ANNUAL,
    UNPAID,
    OTHER
}

public enum LeaveStatus
{
    PENDING,
    APPROVED,
    REJECTED,
    CANCELLED
}

public enum PayrollStatus
{
    DRAFT,
    APPROVED,
    PAID
}

public enum ExpenseStatus
{
    PENDING,
    APPROVED,
    REJECTED
}

public enum RecurrenceFrequency
{
    WEEKLY,
    MONTHLY,
    YEARLY
}

public enum TaxRuleType
{
    VAT,
    TAX,
    SERVICE_CHARGE
}

public enum StockTransferStatus
{
    PENDING,
    APPROVED,
    IN_TRANSIT,
    RECEIVED,
    CANCELLED
}

public enum PrinterType
{
    THERMAL,
    KITCHEN,
    INVOICE,
    BLUETOOTH,
    NETWORK
}

public enum PrintDocumentType
{
    KITCHEN_TICKET,
    RECEIPT
}

/// <summary>No real hardware transmission exists in this build — SENT here just means
/// "successfully queued/logged" (see PrintJobService.CreateJobAsync). FAILED is reserved for
/// future use once real transmission is implemented (e.g. printer unreachable).</summary>
public enum PrintJobStatus
{
    QUEUED,
    SENT,
    FAILED
}
