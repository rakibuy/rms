using Microsoft.EntityFrameworkCore;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Dashboard;
using Uyteck.Application.DTOs.Report;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

/// <summary>Single aggregating read endpoint for the Admin Panel's dashboard. No writes happen here —
/// assembles several small, clear queries rather than one giant query (clarity over cleverness), reusing
/// IReportService/IRawMaterialService for pieces that already exist elsewhere.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IReportService _reportService;
    private readonly IRawMaterialService _rawMaterialService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IDbContextAccessor dbContextAccessor,
        IReportService reportService,
        IRawMaterialService rawMaterialService,
        ILogger<DashboardController> logger)
    {
        _dbContextAccessor = dbContextAccessor;
        _reportService = reportService;
        _rawMaterialService = rawMaterialService;
        _logger = logger;
    }

    [HttpGet("summary")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<DashboardSummaryDto>>> GetSummary([FromQuery] int? branchId)
    {
        try
        {
            var result = await BuildSummaryAsync(branchId);
            return Ok(new ApiResponse<DashboardSummaryDto> { Success = true, Message = "Dashboard summary retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving dashboard summary");
            return BadRequest(new ApiResponse<DashboardSummaryDto> { Success = false, Message = "Error retrieving dashboard summary", Errors = new List<string> { ex.Message } });
        }
    }

    /// <summary>Multi-Branch Rollout (Phase 12): per-active-branch KPI comparison — today's sales, this
    /// month's sales, today's order count, staff present today. Reuses the same query shapes as
    /// BuildSalesAsync/BuildOrdersAsync/BuildStaffAsync, just looped per branch instead of a single
    /// optional branchId filter.</summary>
    [HttpGet("branch-comparison")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<List<BranchComparisonRowDto>>>> GetBranchComparison()
    {
        try
        {
            var result = await BuildBranchComparisonAsync();
            return Ok(new ApiResponse<List<BranchComparisonRowDto>> { Success = true, Message = "Branch comparison retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving branch comparison");
            return BadRequest(new ApiResponse<List<BranchComparisonRowDto>> { Success = false, Message = "Error retrieving branch comparison", Errors = new List<string> { ex.Message } });
        }
    }

    private async Task<List<BranchComparisonRowDto>> BuildBranchComparisonAsync()
    {
        var db = _dbContextAccessor.GetDbContext();
        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var startOfMonth = new DateTime(today.Year, today.Month, 1);

        var branches = await db.Set<Branch>()
            .Where(b => b.IsDeleted == false && b.IsActive)
            .OrderBy(b => b.Name)
            .ToListAsync();

        var result = new List<BranchComparisonRowDto>();

        foreach (var branch in branches)
        {
            var salesToday     = await PaidOrders(db, branch.Id, today, tomorrow).SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
            var salesThisMonth = await PaidOrders(db, branch.Id, startOfMonth, tomorrow).SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            var ordersToday = await db.Set<Order>()
                .CountAsync(o => o.IsDeleted == false && o.BranchId == branch.Id
                                  && o.CreatedAt != null && o.CreatedAt >= today && o.CreatedAt < tomorrow);

            var employeeIds = await db.Set<EmployeeProfile>()
                .Where(e => e.IsDeleted == false && e.IsActive && e.BranchId == branch.Id)
                .Select(e => e.Id)
                .ToListAsync();

            var staffPresent = employeeIds.Count == 0
                ? 0
                : await db.Set<Attendance>()
                    .CountAsync(a => employeeIds.Contains(a.EmployeeProfileId) && a.Date >= today && a.Date < tomorrow
                                     && (a.Status == AttendanceStatus.PRESENT.ToString() || a.Status == AttendanceStatus.LATE.ToString() || a.Status == AttendanceStatus.HALF_DAY.ToString()));

            result.Add(new BranchComparisonRowDto
            {
                BranchId          = branch.Id,
                BranchName        = branch.Name,
                SalesToday        = salesToday,
                SalesThisMonth    = salesThisMonth,
                OrdersToday       = ordersToday,
                StaffPresentToday = staffPresent
            });
        }

        return result;
    }

    private async Task<DashboardSummaryDto> BuildSummaryAsync(int? branchId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var yesterday = today.AddDays(-1);
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek); // Sunday-start week
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var startOfYear = new DateTime(today.Year, 1, 1);

        var dto = new DashboardSummaryDto
        {
            Sales     = await BuildSalesAsync(db, branchId, today, tomorrow, yesterday, startOfWeek, startOfMonth, startOfYear),
            Orders    = await BuildOrdersAsync(db, branchId, today, tomorrow),
            Customers = await BuildCustomersAsync(db, branchId, today, tomorrow, startOfMonth),
            Inventory = await BuildInventoryAsync(branchId),
            Finance   = await BuildFinanceAsync(db, branchId, today, tomorrow),
            Staff     = await BuildStaffAsync(db, branchId, today, tomorrow)
        };

        // Chart-ready arrays
        dto.SalesTrend7Days = (await _reportService.GetSalesReportAsync(branchId, today.AddDays(-6), tomorrow.AddTicks(-1), SalesGroupBy.DAILY)).Buckets;
        dto.RevenueTrend12Months = (await _reportService.GetSalesReportAsync(branchId, startOfMonth.AddMonths(-11), tomorrow.AddTicks(-1), SalesGroupBy.MONTHLY)).Buckets;
        dto.TopSellingItems = await _reportService.GetTopSellingItemsAsync(branchId, startOfMonth, tomorrow.AddTicks(-1), 5);
        dto.PeakHours = await _reportService.GetPeakHoursAsync(branchId, today.AddDays(-29), tomorrow.AddTicks(-1));
        dto.MonthlyGrowth = BuildMonthlyGrowth(dto.RevenueTrend12Months);

        return dto;
    }

    private static List<MonthlyGrowthDto> BuildMonthlyGrowth(List<SalesBucketDto> monthlyBuckets)
    {
        var result = new List<MonthlyGrowthDto>();
        decimal? previous = null;

        foreach (var bucket in monthlyBuckets)
        {
            decimal? growth = previous.HasValue && previous.Value != 0
                ? Math.Round((bucket.Value - previous.Value) / previous.Value * 100m, 2)
                : null;

            result.Add(new MonthlyGrowthDto { Period = bucket.Period, Sales = bucket.Value, GrowthPercent = growth });
            previous = bucket.Value;
        }

        return result;
    }

    private static async Task<DashboardSalesDto> BuildSalesAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId,
        DateTime today, DateTime tomorrow, DateTime yesterday, DateTime startOfWeek, DateTime startOfMonth, DateTime startOfYear)
    {
        async Task<decimal> SumPaid(DateTime from, DateTime to) =>
            await PaidOrders(db, branchId, from, to).SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

        var todaySales     = await SumPaid(today, tomorrow);
        var yesterdaySales = await SumPaid(yesterday, today);

        return new DashboardSalesDto
        {
            Today     = todaySales,
            Yesterday = yesterdaySales,
            ThisWeek  = await SumPaid(startOfWeek, tomorrow),
            ThisMonth = await SumPaid(startOfMonth, tomorrow),
            ThisYear  = await SumPaid(startOfYear, tomorrow),
            GrowthVsYesterdayPercent = yesterdaySales != 0
                ? Math.Round((todaySales - yesterdaySales) / yesterdaySales * 100m, 2)
                : null
        };
    }

    private static async Task<DashboardOrdersDto> BuildOrdersAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime today, DateTime tomorrow)
    {
        var query = db.Set<Order>()
            .Where(o => o.IsDeleted == false && o.CreatedAt != null && o.CreatedAt >= today && o.CreatedAt < tomorrow);
        if (branchId.HasValue) query = query.Where(o => o.BranchId == branchId.Value);

        var orders = await query.ToListAsync();

        var byStatus = orders
            .GroupBy(o => o.Status)
            .Select(g => new OrderStatusCountDto { Status = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        return new DashboardOrdersDto { TotalToday = orders.Count, ByStatus = byStatus };
    }

    private static async Task<DashboardCustomersDto> BuildCustomersAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime today, DateTime tomorrow, DateTime startOfMonth)
    {
        var customers = db.Set<Customer>().Where(c => c.IsDeleted == false);

        var newToday     = await customers.CountAsync(c => c.CreatedAt != null && c.CreatedAt >= today && c.CreatedAt < tomorrow);
        var newThisMonth = await customers.CountAsync(c => c.CreatedAt != null && c.CreatedAt >= startOfMonth && c.CreatedAt < tomorrow);

        async Task<int> ReturningInWindow(DateTime from, DateTime to)
        {
            var ordersQuery = db.Set<Order>()
                .Where(o => o.IsDeleted == false && o.CustomerId != null
                            && o.CreatedAt != null && o.CreatedAt >= from && o.CreatedAt < to);
            if (branchId.HasValue) ordersQuery = ordersQuery.Where(o => o.BranchId == branchId.Value);

            var activeIds = await ordersQuery.Select(o => o.CustomerId!.Value).Distinct().ToListAsync();
            if (activeIds.Count == 0) return 0;

            var counts = await db.Set<Order>()
                .Where(o => o.IsDeleted == false && o.CustomerId != null && activeIds.Contains(o.CustomerId!.Value))
                .GroupBy(o => o.CustomerId!.Value)
                .Select(g => g.Count())
                .ToListAsync();

            return counts.Count(c => c > 1);
        }

        return new DashboardCustomersDto
        {
            NewToday           = newToday,
            ReturningToday     = await ReturningInWindow(today, tomorrow),
            NewThisMonth       = newThisMonth,
            ReturningThisMonth = await ReturningInWindow(startOfMonth, tomorrow)
        };
    }

    private async Task<DashboardInventoryDto> BuildInventoryAsync(int? branchId)
    {
        var lowStock = await _rawMaterialService.GetLowStockAsync(branchId);
        var expiring = await _rawMaterialService.GetExpiringAsync(branchId, 7);

        return new DashboardInventoryDto
        {
            LowStockCount     = lowStock.Count,
            OutOfStockCount   = lowStock.Count(x => x.CurrentStock <= 0),
            ExpiringSoonCount = expiring.Count
        };
    }

    private static async Task<DashboardFinanceDto> BuildFinanceAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime today, DateTime tomorrow)
    {
        var paidToday = await PaidOrders(db, branchId, today, tomorrow).ToListAsync();

        var breakdown = paidToday
            .GroupBy(o => o.PaymentMethod ?? "UNKNOWN")
            .Select(g => new PaymentMethodTotalDto { PaymentMethod = g.Key, Amount = g.Sum(o => o.TotalAmount) })
            .OrderByDescending(x => x.Amount)
            .ToList();

        decimal Amount(string method) => breakdown.FirstOrDefault(b => b.PaymentMethod == method)?.Amount ?? 0;
        var mobileBankingMethods = new[] { "BKASH", "NAGAD", "ROCKET" };

        var dueQuery = db.Set<Order>()
            .Where(o => o.IsDeleted == false && o.PaymentStatus != PaymentStatus.PAID.ToString()
                        && o.CreatedAt != null && o.CreatedAt >= today && o.CreatedAt < tomorrow);
        if (branchId.HasValue) dueQuery = dueQuery.Where(o => o.BranchId == branchId.Value);
        var dueAmount = await dueQuery.SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

        var expenseQuery = db.Set<Expense>()
            .Where(e => e.IsDeleted == false && e.Status == ExpenseStatus.APPROVED.ToString()
                        && e.ExpenseDate >= today && e.ExpenseDate < tomorrow);
        if (branchId.HasValue) expenseQuery = expenseQuery.Where(e => e.BranchId == branchId.Value);
        var todayExpenses = await expenseQuery.SumAsync(e => (decimal?)e.Amount) ?? 0;

        var todaySales = paidToday.Sum(o => o.TotalAmount);

        return new DashboardFinanceDto
        {
            CashToday            = Amount("CASH"),
            CardToday            = Amount("CARD"),
            MobileBankingToday   = breakdown.Where(b => mobileBankingMethods.Contains(b.PaymentMethod)).Sum(b => b.Amount),
            DueAmount            = dueAmount,
            TodayExpenses        = todayExpenses,
            TodayEstimatedProfit = todaySales - todayExpenses,
            PaymentBreakdownToday = breakdown
        };
    }

    private static async Task<DashboardStaffDto> BuildStaffAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime today, DateTime tomorrow)
    {
        var employeesQuery = db.Set<EmployeeProfile>().Where(e => e.IsDeleted == false && e.IsActive);
        if (branchId.HasValue) employeesQuery = employeesQuery.Where(e => e.BranchId == branchId.Value);
        var totalActive = await employeesQuery.CountAsync();

        var employeeIds = await employeesQuery.Select(e => e.Id).ToListAsync();

        var attendanceToday = await db.Set<Attendance>()
            .Where(a => employeeIds.Contains(a.EmployeeProfileId) && a.Date >= today && a.Date < tomorrow)
            .ToListAsync();

        var present = attendanceToday.Count(a =>
            a.Status == AttendanceStatus.PRESENT.ToString() || a.Status == AttendanceStatus.LATE.ToString() || a.Status == AttendanceStatus.HALF_DAY.ToString());
        var absent = attendanceToday.Count(a => a.Status == AttendanceStatus.ABSENT.ToString());

        var activeShifts = await db.Set<ShiftAssignment>()
            .Where(s => employeeIds.Contains(s.EmployeeProfileId) && s.Date >= today && s.Date < tomorrow)
            .CountAsync();

        return new DashboardStaffDto
        {
            PresentToday        = present,
            AbsentToday         = absent,
            ActiveShiftsToday   = activeShifts,
            TotalActiveEmployees = totalActive
        };
    }

    private static IQueryable<Order> PaidOrders(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime from, DateTime to)
    {
        var query = db.Set<Order>()
            .Where(o => o.IsDeleted == false
                        && o.PaymentStatus == PaymentStatus.PAID.ToString()
                        && o.CreatedAt != null && o.CreatedAt >= from && o.CreatedAt < to);

        if (branchId.HasValue) query = query.Where(o => o.BranchId == branchId.Value);

        return query;
    }
}
