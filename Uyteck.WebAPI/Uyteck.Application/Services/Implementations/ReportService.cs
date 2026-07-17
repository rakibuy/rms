using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Report;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Read-only aggregation reports (Sales/Inventory/Customer/Employee/Tax/Purchase/Kitchen/Delivery)
/// derived entirely from existing transactional tables — no writes happen here. Mirrors
/// AccountingReportService's style: raw IDbContextAccessor queries, notes fields documenting any
/// simplification, no new persistence.</summary>
public class ReportService : IReportService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IRawMaterialService _rawMaterialService;
    private readonly ILogger<ReportService> _logger;

    public ReportService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IRawMaterialService rawMaterialService,
        ILogger<ReportService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _rawMaterialService = rawMaterialService;
        _logger = logger;
    }

    // ────────────────────────────────────────────────────────────────────
    // 1. Sales Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<SalesReportDto> GetSalesReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo, SalesGroupBy groupBy)
    {
        var db = _dbContextAccessor.GetDbContext();
        var orders = await PaidOrdersQuery(db, branchId, dateFrom, dateTo).ToListAsync();

        var buckets = BucketOrders(orders, groupBy);
        var topItems = await GetTopSellingItemsInternalAsync(db, branchId, dateFrom, dateTo, 10);
        var peakHours = BuildPeakHours(orders);

        return new SalesReportDto
        {
            GroupBy      = groupBy,
            TotalSales   = orders.Sum(o => o.TotalAmount),
            TotalOrders  = orders.Count,
            Buckets      = buckets,
            TopSellingItems = topItems,
            PeakHours    = peakHours
        };
    }

    private static List<SalesBucketDto> BucketOrders(List<Order> orders, SalesGroupBy groupBy)
    {
        IEnumerable<IGrouping<string, Order>> grouped = groupBy switch
        {
            SalesGroupBy.HOURLY  => orders.GroupBy(o => o.CreatedAt!.Value.ToString("HH:00")),
            SalesGroupBy.DAILY   => orders.GroupBy(o => o.CreatedAt!.Value.ToString("yyyy-MM-dd")),
            SalesGroupBy.MONTHLY => orders.GroupBy(o => o.CreatedAt!.Value.ToString("yyyy-MM")),
            SalesGroupBy.YEARLY  => orders.GroupBy(o => o.CreatedAt!.Value.ToString("yyyy")),
            _ => orders.GroupBy(o => o.CreatedAt!.Value.ToString("yyyy-MM-dd"))
        };

        return grouped
            .Select(g => new SalesBucketDto { Period = g.Key, Value = g.Sum(o => o.TotalAmount), OrderCount = g.Count() })
            .OrderBy(b => b.Period)
            .ToList();
    }

    private static List<PeakHourDto> BuildPeakHours(List<Order> orders)
    {
        var byHour = orders
            .GroupBy(o => o.CreatedAt!.Value.Hour)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enumerable.Range(0, 24)
            .Select(h => new PeakHourDto { Hour = h, OrderCount = byHour.TryGetValue(h, out var c) ? c : 0 })
            .OrderByDescending(p => p.OrderCount)
            .ToList();
    }

    private static async Task<List<TopSellingItemDto>> GetTopSellingItemsInternalAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime dateFrom, DateTime dateTo, int take)
    {
        var query =
            from oi in db.Set<OrderItem>()
            join o in PaidOrdersQuery(db, branchId, dateFrom, dateTo) on oi.OrderId equals o.Id
            group oi by oi.MenuItemNameSnapshot into g
            select new TopSellingItemDto
            {
                MenuItemName = g.Key,
                QuantitySold = g.Sum(x => x.Quantity),
                Revenue      = g.Sum(x => x.LineTotal)
            };

        return await query
            .OrderByDescending(x => x.QuantitySold)
            .Take(take)
            .ToListAsync();
    }

    // Exposed for DashboardController reuse without duplicating the query.
    public async Task<List<TopSellingItemDto>> GetTopSellingItemsAsync(int? branchId, DateTime dateFrom, DateTime dateTo, int take = 5)
    {
        var db = _dbContextAccessor.GetDbContext();
        return await GetTopSellingItemsInternalAsync(db, branchId, dateFrom, dateTo, take);
    }

    public async Task<List<PeakHourDto>> GetPeakHoursAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();
        var orders = await PaidOrdersQuery(db, branchId, dateFrom, dateTo).ToListAsync();
        return BuildPeakHours(orders);
    }

    // ────────────────────────────────────────────────────────────────────
    // 2. Inventory Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<InventoryReportDto> GetInventoryReportAsync(int? branchId)
    {
        var db = _dbContextAccessor.GetDbContext();

        var lowStock   = await _rawMaterialService.GetLowStockAsync(branchId);
        var expiring   = await _rawMaterialService.GetExpiringAsync(branchId, 7);

        var rawMaterialsQuery = db.Set<RawMaterial>().Where(rm => rm.IsDeleted == false);
        if (branchId.HasValue) rawMaterialsQuery = rawMaterialsQuery.Where(rm => rm.BranchId == branchId.Value);

        var totalValue = await rawMaterialsQuery.SumAsync(rm => (decimal?)(rm.CurrentStock * rm.CostPerUnit)) ?? 0;
        var outOfStockCount = await rawMaterialsQuery.CountAsync(rm => rm.CurrentStock <= 0);

        var outOfStockItems = lowStock.Where(x => x.CurrentStock <= 0).ToList();

        return new InventoryReportDto
        {
            TotalInventoryValue = totalValue,
            LowStockCount       = lowStock.Count,
            OutOfStockCount     = outOfStockCount,
            ExpiringSoonCount   = expiring.Count,
            LowStockItems       = lowStock,
            OutOfStockItems     = outOfStockItems,
            ExpiringItems       = expiring
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // 3. Customer Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<CustomerReportDto> GetCustomerReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        var customersQuery = db.Set<Customer>().Where(c => c.IsDeleted == false);

        var newCustomers = await customersQuery
            .Where(c => c.CreatedAt != null && c.CreatedAt >= dateFrom && c.CreatedAt <= dateTo)
            .CountAsync();

        // Orders in period (paid or not — customer activity), used to find who was active in the window.
        var ordersInPeriodQuery = db.Set<Order>()
            .Where(o => o.IsDeleted == false && o.CustomerId != null
                        && o.CreatedAt != null && o.CreatedAt >= dateFrom && o.CreatedAt <= dateTo);
        if (branchId.HasValue) ordersInPeriodQuery = ordersInPeriodQuery.Where(o => o.BranchId == branchId.Value);

        var activeCustomerIds = await ordersInPeriodQuery
            .Select(o => o.CustomerId!.Value)
            .Distinct()
            .ToListAsync();

        // Returning = active in period AND has more than 1 order overall (any time, any branch scope removed
        // intentionally — "returning" is a customer-level trait, not branch-scoped).
        var allOrdersCountByCustomer = await db.Set<Order>()
            .Where(o => o.IsDeleted == false && o.CustomerId != null && activeCustomerIds.Contains(o.CustomerId!.Value))
            .GroupBy(o => o.CustomerId!.Value)
            .Select(g => new { CustomerId = g.Key, Count = g.Count() })
            .ToListAsync();

        var returningCount = allOrdersCountByCustomer.Count(x => x.Count > 1);

        // Top customers by total spend (paid orders) — all-time spend, not period-scoped, mirrors typical
        // "top customers" reporting (period-scoped spend is available via ByDay-style reports elsewhere).
        var topCustomersQuery =
            from o in PaidOrdersQuery(db, branchId, dateFrom, dateTo)
            where o.CustomerId != null
            join c in db.Set<Customer>() on o.CustomerId equals c.Id
            group o by new { c.Id, c.Name, c.Phone } into g
            select new TopCustomerDto
            {
                CustomerId = g.Key.Id,
                Name       = g.Key.Name,
                Phone      = g.Key.Phone,
                OrderCount = g.Count(),
                TotalSpend = g.Sum(x => x.TotalAmount)
            };

        var topCustomers = await topCustomersQuery
            .OrderByDescending(x => x.TotalSpend)
            .Take(10)
            .ToListAsync();

        return new CustomerReportDto
        {
            NewCustomers           = newCustomers,
            ReturningCustomers     = returningCount,
            TotalCustomersInPeriod = activeCustomerIds.Count,
            TopCustomers           = topCustomers
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // 4. Employee / Attendance Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<EmployeeReportDto> GetEmployeeReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        var employeesQuery = db.Set<EmployeeProfile>().Where(e => e.IsDeleted == false);
        if (branchId.HasValue) employeesQuery = employeesQuery.Where(e => e.BranchId == branchId.Value);

        var employees = await employeesQuery
            .Include(e => e.User)
            .ToListAsync();

        var employeeIds = employees.Select(e => e.Id).ToList();

        var attendances = await db.Set<Attendance>()
            .Where(a => employeeIds.Contains(a.EmployeeProfileId) && a.Date >= dateFrom && a.Date <= dateTo)
            .ToListAsync();

        var attendanceByEmployee = attendances.GroupBy(a => a.EmployeeProfileId).ToDictionary(g => g.Key, g => g.ToList());

        var summaries = employees.Select(e =>
        {
            var att = attendanceByEmployee.TryGetValue(e.Id, out var list) ? list : new List<Attendance>();

            return new EmployeeAttendanceSummaryDto
            {
                EmployeeProfileId  = e.Id,
                EmployeeCode       = e.EmployeeCode,
                EmployeeName       = $"{e.User?.FirstName} {e.User?.LastName}".Trim(),
                PresentDays        = att.Count(a => a.Status == AttendanceStatus.PRESENT.ToString()),
                AbsentDays         = att.Count(a => a.Status == AttendanceStatus.ABSENT.ToString()),
                LateDays           = att.Count(a => a.Status == AttendanceStatus.LATE.ToString()),
                HalfDays           = att.Count(a => a.Status == AttendanceStatus.HALF_DAY.ToString()),
                OnLeaveDays        = att.Count(a => a.Status == AttendanceStatus.ON_LEAVE.ToString()),
                TotalWorkedHours   = att.Sum(a => a.WorkedHours ?? 0),
                TotalOvertimeHours = att.Sum(a => a.OvertimeHours)
            };
        })
        .OrderBy(s => s.EmployeeName)
        .ToList();

        return new EmployeeReportDto { Employees = summaries };
    }

    // ────────────────────────────────────────────────────────────────────
    // 5. VAT / Tax Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<VatTaxReportDto> GetVatTaxReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();
        var orders = await PaidOrdersQuery(db, branchId, dateFrom, dateTo).ToListAsync();

        var byDay = orders
            .GroupBy(o => o.CreatedAt!.Value.Date)
            .Select(g => new VatTaxByDayDto
            {
                Date                = g.Key,
                VatAmount           = g.Sum(o => o.VatAmount),
                TaxAmount           = g.Sum(o => o.TaxAmount),
                ServiceChargeAmount = g.Sum(o => o.ServiceChargeAmount)
            })
            .OrderBy(d => d.Date)
            .ToList();

        var totalVat = orders.Sum(o => o.VatAmount);
        var totalTax = orders.Sum(o => o.TaxAmount);
        var totalSc  = orders.Sum(o => o.ServiceChargeAmount);

        return new VatTaxReportDto
        {
            TotalVat           = totalVat,
            TotalTax           = totalTax,
            TotalServiceCharge = totalSc,
            GrandTotal         = totalVat + totalTax + totalSc,
            ByDay              = byDay
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // 6. Purchase Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<PurchaseReportDto> GetPurchaseReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query = db.Set<PurchaseOrder>()
            .Where(p => p.IsDeleted == false
                        && p.Status != PurchaseOrderStatus.CANCELLED.ToString()
                        && p.OrderDate >= dateFrom && p.OrderDate <= dateTo);
        if (branchId.HasValue) query = query.Where(p => p.BranchId == branchId.Value);

        var purchaseOrders = await query.Include(p => p.Supplier).ToListAsync();

        var bySupplier = purchaseOrders
            .GroupBy(p => new { p.SupplierId, p.Supplier.CompanyName })
            .Select(g => new PurchaseBySupplierDto
            {
                SupplierId   = g.Key.SupplierId,
                SupplierName = g.Key.CompanyName,
                OrderCount   = g.Count(),
                TotalAmount  = g.Sum(p => p.TotalAmount),
                PaidAmount   = g.Sum(p => p.PaidAmount)
            })
            .OrderByDescending(s => s.TotalAmount)
            .ToList();

        var byPeriod = purchaseOrders
            .GroupBy(p => p.OrderDate.ToString("yyyy-MM-dd"))
            .Select(g => new PurchaseByPeriodDto { Period = g.Key, Amount = g.Sum(p => p.TotalAmount) })
            .OrderBy(x => x.Period)
            .ToList();

        var totalAmount = purchaseOrders.Sum(p => p.TotalAmount);
        var totalPaid   = purchaseOrders.Sum(p => p.PaidAmount);

        return new PurchaseReportDto
        {
            TotalPurchaseAmount = totalAmount,
            TotalPaidAmount     = totalPaid,
            TotalDueAmount      = totalAmount - totalPaid,
            BySupplier          = bySupplier,
            ByPeriod            = byPeriod
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // 7. Kitchen Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<KitchenReportDto> GetKitchenReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query =
            from oi in db.Set<OrderItem>()
            join o in db.Set<Order>() on oi.OrderId equals o.Id
            where o.IsDeleted == false && o.CreatedAt != null && o.CreatedAt >= dateFrom && o.CreatedAt <= dateTo
            select new { oi, o };

        if (branchId.HasValue) query = query.Where(x => x.o.BranchId == branchId.Value);

        var items = await query.Select(x => x.oi).ToListAsync();

        var byStatus = items
            .GroupBy(i => i.KitchenStatus)
            .Select(g => new KitchenStatusCountDto { Status = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var byPriority = items
            .GroupBy(i => i.Priority)
            .Select(g => new KitchenPriorityCountDto { Priority = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var withPrepTime = items.Where(i => i.PreparationTimeMinutes.HasValue).ToList();

        return new KitchenReportDto
        {
            ByStatus   = byStatus,
            ByPriority = byPriority,
            AveragePreparationTimeMinutes = withPrepTime.Count > 0
                ? withPrepTime.Average(i => (decimal)i.PreparationTimeMinutes!.Value)
                : null,
            ItemsWithPreparationTimeRecorded = withPrepTime.Count,
            TotalItems = items.Count
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // 8. Delivery Report
    // ────────────────────────────────────────────────────────────────────

    public async Task<DeliveryReportDto> GetDeliveryReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query =
            from d in db.Set<Delivery>()
            join o in db.Set<Order>() on d.OrderId equals o.Id
            where o.IsDeleted == false && d.CreatedAt != null && d.CreatedAt >= dateFrom && d.CreatedAt <= dateTo
            select new { d, o };

        if (branchId.HasValue) query = query.Where(x => x.o.BranchId == branchId.Value);

        var deliveries = await query.Select(x => x.d).ToListAsync();

        var byStatus = deliveries
            .GroupBy(d => d.Status)
            .Select(g => new DeliveryStatusCountDto { Status = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var withDuration = deliveries
            .Where(d => d.AssignedAt.HasValue && d.DeliveredAt.HasValue)
            .Select(d => (decimal)(d.DeliveredAt!.Value - d.AssignedAt!.Value).TotalMinutes)
            .ToList();

        return new DeliveryReportDto
        {
            ByStatus = byStatus,
            AverageDeliveryDurationMinutes = withDuration.Count > 0 ? withDuration.Average() : null,
            DeliveriesWithDurationRecorded = withDuration.Count,
            TotalDeliveries = deliveries.Count,
            TotalDeliveryCharges = deliveries.Sum(d => d.DeliveryCharge)
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    internal static IQueryable<Order> PaidOrdersQuery(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var query = db.Set<Order>()
            .Where(o => o.IsDeleted == false
                        && o.PaymentStatus == PaymentStatus.PAID.ToString()
                        && o.CreatedAt != null
                        && o.CreatedAt >= dateFrom && o.CreatedAt <= dateTo);

        if (branchId.HasValue) query = query.Where(o => o.BranchId == branchId.Value);

        return query;
    }
}
