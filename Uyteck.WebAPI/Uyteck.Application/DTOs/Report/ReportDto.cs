namespace Uyteck.Application.DTOs.Report;

// ── Sales Report ─────────────────────────────────────────────────────────────

public enum SalesGroupBy
{
    HOURLY,
    DAILY,
    MONTHLY,
    YEARLY
}

public class SalesBucketDto
{
    /// <summary>Bucket label — e.g. "2026-07-13" (DAILY), "2026-07" (MONTHLY), "2026" (YEARLY), "14:00" (HOURLY).</summary>
    public string  Period { get; set; } = null!;
    public decimal Value  { get; set; }
    public int     OrderCount { get; set; }
}

public class TopSellingItemDto
{
    public string MenuItemName { get; set; } = null!;
    public int    QuantitySold { get; set; }
    public decimal Revenue     { get; set; }
}

public class PeakHourDto
{
    /// <summary>0-23.</summary>
    public int Hour       { get; set; }
    public int OrderCount { get; set; }
}

public class SalesReportDto
{
    public SalesGroupBy GroupBy { get; set; }
    public decimal TotalSales   { get; set; }
    public int     TotalOrders  { get; set; }
    public List<SalesBucketDto>     Buckets         { get; set; } = new();
    public List<TopSellingItemDto>  TopSellingItems { get; set; } = new();
    public List<PeakHourDto>        PeakHours       { get; set; } = new();
}

// ── Inventory Report ────────────────────────────────────────────────────────

public class InventoryReportDto
{
    public decimal TotalInventoryValue { get; set; }
    public int      LowStockCount      { get; set; }
    public int      OutOfStockCount    { get; set; }
    public int      ExpiringSoonCount  { get; set; }
    public List<Uyteck.Application.DTOs.RawMaterial.RawMaterialDto> LowStockItems { get; set; } = new();
    public List<Uyteck.Application.DTOs.RawMaterial.RawMaterialDto> OutOfStockItems { get; set; } = new();
    public List<Uyteck.Application.DTOs.RawMaterial.ExpiringBatchDto> ExpiringItems { get; set; } = new();
}

// ── Customer Report ──────────────────────────────────────────────────────────

public class TopCustomerDto
{
    public int     CustomerId { get; set; }
    public string  Name       { get; set; } = null!;
    public string  Phone      { get; set; } = null!;
    public int     OrderCount { get; set; }
    public decimal TotalSpend { get; set; }
}

public class CustomerReportDto
{
    public int NewCustomers        { get; set; }
    public int ReturningCustomers  { get; set; }
    public int TotalCustomersInPeriod { get; set; }
    public List<TopCustomerDto> TopCustomers { get; set; } = new();
}

// ── Employee / Attendance Report ────────────────────────────────────────────

public class EmployeeAttendanceSummaryDto
{
    public int    EmployeeProfileId { get; set; }
    public string EmployeeCode      { get; set; } = null!;
    public string EmployeeName      { get; set; } = null!;
    public int    PresentDays       { get; set; }
    public int    AbsentDays        { get; set; }
    public int    LateDays          { get; set; }
    public int    HalfDays          { get; set; }
    public int    OnLeaveDays       { get; set; }
    public decimal TotalWorkedHours { get; set; }
    public decimal TotalOvertimeHours { get; set; }
}

public class EmployeeReportDto
{
    public List<EmployeeAttendanceSummaryDto> Employees { get; set; } = new();
}

// ── VAT / Tax Report ─────────────────────────────────────────────────────────

public class VatTaxByDayDto
{
    public DateTime Date               { get; set; }
    public decimal  VatAmount          { get; set; }
    public decimal  TaxAmount          { get; set; }
    public decimal  ServiceChargeAmount { get; set; }
}

public class VatTaxReportDto
{
    public decimal TotalVat            { get; set; }
    public decimal TotalTax            { get; set; }
    public decimal TotalServiceCharge  { get; set; }
    public decimal GrandTotal          { get; set; }
    public List<VatTaxByDayDto> ByDay  { get; set; } = new();
}

// ── Purchase Report ──────────────────────────────────────────────────────────

public class PurchaseBySupplierDto
{
    public int     SupplierId   { get; set; }
    public string  SupplierName { get; set; } = null!;
    public int     OrderCount   { get; set; }
    public decimal TotalAmount  { get; set; }
    public decimal PaidAmount   { get; set; }
}

public class PurchaseByPeriodDto
{
    public string  Period { get; set; } = null!; // "yyyy-MM-dd"
    public decimal Amount { get; set; }
}

public class PurchaseReportDto
{
    public decimal TotalPurchaseAmount { get; set; }
    public decimal TotalPaidAmount     { get; set; }
    public decimal TotalDueAmount      { get; set; }
    public List<PurchaseBySupplierDto> BySupplier { get; set; } = new();
    public List<PurchaseByPeriodDto>   ByPeriod   { get; set; } = new();
}

// ── Kitchen Report ───────────────────────────────────────────────────────────

public class KitchenStatusCountDto
{
    public string Status { get; set; } = null!;
    public int    Count  { get; set; }
}

public class KitchenPriorityCountDto
{
    public string Priority { get; set; } = null!;
    public int    Count    { get; set; }
}

public class KitchenReportDto
{
    public List<KitchenStatusCountDto>   ByStatus   { get; set; } = new();
    public List<KitchenPriorityCountDto> ByPriority { get; set; } = new();

    /// <summary>Average of OrderItem.PreparationTimeMinutes across items where it was actually recorded.
    /// Null when no item in range has a recorded value.</summary>
    public decimal? AveragePreparationTimeMinutes { get; set; }

    public int ItemsWithPreparationTimeRecorded { get; set; }
    public int TotalItems { get; set; }

    /// <summary>Honesty note: OrderItem/Order schema tracks only the current KitchenStatus and an optional
    /// PreparationTimeMinutes — there are no per-transition timestamps (e.g. when an item moved
    /// NEW→ACCEPTED→COOKING→READY), so true cook-time / queue-time analytics cannot be derived here.</summary>
    public string Notes { get; set; } =
        "Limitation: OrderItem has no per-status-transition timestamps, only the current KitchenStatus and an " +
        "optional manually-set PreparationTimeMinutes. Average prep time reflects only items where that field " +
        "was recorded — this is not derived from timestamp deltas.";
}

// ── Delivery Report ──────────────────────────────────────────────────────────

public class DeliveryStatusCountDto
{
    public string Status { get; set; } = null!;
    public int    Count  { get; set; }
}

public class DeliveryReportDto
{
    public List<DeliveryStatusCountDto> ByStatus { get; set; } = new();

    /// <summary>Average minutes from AssignedAt to DeliveredAt, only for deliveries where both are set.</summary>
    public decimal? AverageDeliveryDurationMinutes { get; set; }

    public int DeliveriesWithDurationRecorded { get; set; }
    public int TotalDeliveries { get; set; }
    public decimal TotalDeliveryCharges { get; set; }
}
