using Uyteck.Application.DTOs.Report;

namespace Uyteck.Application.DTOs.Dashboard;

// ── Sales block ──────────────────────────────────────────────────────────────

public class DashboardSalesDto
{
    public decimal Today     { get; set; }
    public decimal Yesterday { get; set; }
    public decimal ThisWeek  { get; set; }
    public decimal ThisMonth { get; set; }
    public decimal ThisYear  { get; set; }

    /// <summary>(Today − Yesterday) / Yesterday * 100. Null when Yesterday is 0 (avoid div-by-zero).</summary>
    public decimal? GrowthVsYesterdayPercent { get; set; }
}

// ── Orders block ─────────────────────────────────────────────────────────────

public class OrderStatusCountDto
{
    public string Status { get; set; } = null!;
    public int    Count  { get; set; }
}

public class DashboardOrdersDto
{
    public int TotalToday { get; set; }
    public List<OrderStatusCountDto> ByStatus { get; set; } = new();
}

// ── Customers block ──────────────────────────────────────────────────────────

public class DashboardCustomersDto
{
    public int NewToday      { get; set; }
    public int ReturningToday { get; set; }
    public int NewThisMonth  { get; set; }
    public int ReturningThisMonth { get; set; }
}

// ── Inventory block ──────────────────────────────────────────────────────────

public class DashboardInventoryDto
{
    public int LowStockCount     { get; set; }
    public int OutOfStockCount   { get; set; }
    public int ExpiringSoonCount { get; set; }
}

// ── Finance block ────────────────────────────────────────────────────────────

public class PaymentMethodTotalDto
{
    public string  PaymentMethod { get; set; } = null!;
    public decimal Amount        { get; set; }
}

public class DashboardFinanceDto
{
    public decimal CashToday          { get; set; }
    public decimal CardToday          { get; set; }
    public decimal MobileBankingToday { get; set; }
    public decimal DueAmount          { get; set; }
    public decimal TodayExpenses      { get; set; }
    public decimal TodayEstimatedProfit { get; set; }
    public List<PaymentMethodTotalDto> PaymentBreakdownToday { get; set; } = new();
}

// ── Staff block ──────────────────────────────────────────────────────────────

public class DashboardStaffDto
{
    public int PresentToday    { get; set; }
    public int AbsentToday     { get; set; }
    public int ActiveShiftsToday { get; set; }
    public int TotalActiveEmployees { get; set; }
}

// ── Full payload ─────────────────────────────────────────────────────────────

public class DashboardSummaryDto
{
    public DashboardSalesDto      Sales     { get; set; } = new();
    public DashboardOrdersDto     Orders    { get; set; } = new();
    public DashboardCustomersDto  Customers { get; set; } = new();
    public DashboardInventoryDto  Inventory { get; set; } = new();
    public DashboardFinanceDto    Finance   { get; set; } = new();
    public DashboardStaffDto      Staff     { get; set; } = new();

    // Chart-ready arrays
    public List<SalesBucketDto>    SalesTrend7Days   { get; set; } = new();
    public List<SalesBucketDto>    RevenueTrend12Months { get; set; } = new();
    public List<TopSellingItemDto> TopSellingItems   { get; set; } = new();
    public List<PeakHourDto>       PeakHours         { get; set; } = new();

    /// <summary>Month-over-month sales growth % for the last up-to-12 months (each entry compares to the
    /// previous month in the same list; the first entry has Value = null-equivalent via 0 since there's no
    /// prior month in range — surfaced as MonthlyGrowthDto.GrowthPercent = null in that case).</summary>
    public List<MonthlyGrowthDto> MonthlyGrowth { get; set; } = new();
}

public class MonthlyGrowthDto
{
    public string  Period        { get; set; } = null!; // "yyyy-MM"
    public decimal Sales         { get; set; }
    public decimal? GrowthPercent { get; set; }
}

// ── Branch comparison (Multi-Branch Rollout, Phase 12) ───────────────────────

/// <summary>One row per active Branch — today's sales, this month's sales, today's order count, and
/// staff present today. Reuses the same query patterns as BuildSalesAsync/BuildOrdersAsync/BuildStaffAsync
/// (single-branch filter), just looped per branch instead of taking an optional branchId filter.</summary>
public class BranchComparisonRowDto
{
    public int     BranchId          { get; set; }
    public string  BranchName        { get; set; } = null!;
    public decimal SalesToday        { get; set; }
    public decimal SalesThisMonth    { get; set; }
    public int     OrdersToday       { get; set; }
    public int     StaffPresentToday { get; set; }
}
