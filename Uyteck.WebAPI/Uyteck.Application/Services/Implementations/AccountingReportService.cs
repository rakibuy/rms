using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.AccountingReport;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Read-only aggregation reports derived from existing transactional tables (Order, Expense,
/// PurchaseOrder, RawMaterial) rather than a full GAAP double-entry ledger — see the class-level notes on
/// each DTO for the exact simplifications applied. No new rows are ever written by this service.</summary>
public class AccountingReportService : IAccountingReportService
{
    /// <summary>Mirrors OrderService.ValidPaymentMethods — CASH is the only channel treated as "cash" for
    /// the Cash Book / Bank Book split; everything else is treated as a non-cash/bank channel.</summary>
    private const string CashPaymentMethod = "CASH";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly ILogger<AccountingReportService> _logger;

    public AccountingReportService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        ILogger<AccountingReportService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _logger = logger;
    }

    public async Task<IncomeSummaryDto> GetIncomeSummaryAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();
        var orders = await PaidOrdersQuery(db, branchId, dateFrom, dateTo).ToListAsync();

        var byDay = orders
            .GroupBy(o => o.CreatedAt!.Value.Date)
            .Select(g => new IncomeByDayDto { Date = g.Key, Amount = g.Sum(o => o.TotalAmount) })
            .OrderBy(d => d.Date)
            .ToList();

        var byMethod = orders
            .GroupBy(o => o.PaymentMethod ?? "UNKNOWN")
            .Select(g => new IncomeByPaymentMethodDto { PaymentMethod = g.Key, Amount = g.Sum(o => o.TotalAmount) })
            .OrderByDescending(m => m.Amount)
            .ToList();

        return new IncomeSummaryDto
        {
            TotalIncome     = orders.Sum(o => o.TotalAmount),
            ByDay           = byDay,
            ByPaymentMethod = byMethod
        };
    }

    public async Task<CashBookDto> GetCashBookAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        // Inflows: paid orders settled in CASH.
        var cashOrders = await PaidOrdersQuery(db, branchId, dateFrom, dateTo)
            .Where(o => o.PaymentMethod == CashPaymentMethod)
            .ToListAsync();

        var rows = cashOrders.Select(o => new LedgerRowDto
        {
            Date        = o.CreatedAt!.Value,
            Description = $"Order {o.OrderNumber}",
            Type        = "INFLOW",
            Source      = "Order",
            Inflow      = o.TotalAmount,
            Outflow     = 0
        }).ToList();

        // Outflows: APPROVED expenses.
        var expenseRows = await GetApprovedExpenseRowsAsync(db, branchId, dateFrom, dateTo);
        rows.AddRange(expenseRows);

        // Outflows: PurchaseOrder payments (no cash/bank distinction exists on PurchaseOrder — simplification
        // documented on CashBookDto.Notes — so ALL purchase payments are included here as one outflow list).
        var purchaseRows = await GetPurchaseOrderPaymentRowsAsync(db, branchId, dateFrom, dateTo);
        rows.AddRange(purchaseRows);

        return BuildLedger<CashBookDto>(rows);
    }

    public async Task<BankBookDto> GetBankBookAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        // Inflows: paid orders settled via any non-cash channel (CARD/BKASH/NAGAD/ROCKET/SSLCOMMERZ/STRIPE/PAYPAL/WALLET/DUE).
        var nonCashOrders = await PaidOrdersQuery(db, branchId, dateFrom, dateTo)
            .Where(o => o.PaymentMethod != CashPaymentMethod)
            .ToListAsync();

        var rows = nonCashOrders.Select(o => new LedgerRowDto
        {
            Date        = o.CreatedAt!.Value,
            Description = $"Order {o.OrderNumber} ({o.PaymentMethod})",
            Type        = "INFLOW",
            Source      = "Order",
            Inflow      = o.TotalAmount,
            Outflow     = 0
        }).ToList();

        // Simplification (see BankBookDto.Notes): expense/purchase outflows have no cash/bank channel
        // tracked, so they are reported in the Cash Book only, not duplicated here.

        return BuildLedger<BankBookDto>(rows);
    }

    public async Task<ProfitAndLossDto> GetProfitAndLossAsync(int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var db = _dbContextAccessor.GetDbContext();

        var revenue = await PaidOrdersQuery(db, branchId, dateFrom, dateTo).SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

        var expensesQuery = db.Set<Expense>()
            .Where(e => e.IsDeleted == false
                        && e.Status == ExpenseStatus.APPROVED.ToString()
                        && e.ExpenseDate >= dateFrom && e.ExpenseDate <= dateTo);
        if (branchId.HasValue) expensesQuery = expensesQuery.Where(e => e.BranchId == branchId.Value);
        var expenses = await expensesQuery.SumAsync(e => (decimal?)e.Amount) ?? 0;

        // COGS: sum(RecipeIngredient.Quantity * OrderItem.Quantity * RawMaterial.CostPerUnit) for paid orders
        // in range, for order items whose menu item has a Recipe (items without one simply contribute no
        // COGS, mirroring the recipe stock-deduction hook in OrderService which also skips them).
        // Wrapped in try/catch (CogsIncluded=false on failure) so the P&L still returns a confident
        // Revenue - Expenses number even if a COGS query fails for an unforeseen data reason.
        decimal cogs = 0;
        bool cogsIncluded = true;
        try
        {
            // Quantity sold per recipe within the paid-orders-in-range set.
            var soldQuantityByRecipe = await (
                from oi in db.Set<OrderItem>()
                join o in PaidOrdersQuery(db, branchId, dateFrom, dateTo) on oi.OrderId equals o.Id
                join r in db.Set<Recipe>() on oi.MenuItemId equals r.MenuItemId
                group oi.Quantity by r.Id into g
                select new { RecipeId = g.Key, TotalQuantitySold = g.Sum() }
            ).ToListAsync();

            if (soldQuantityByRecipe.Count > 0)
            {
                var recipeIds = soldQuantityByRecipe.Select(x => x.RecipeId).ToList();
                var ingredientsByRecipe = await db.Set<RecipeIngredient>()
                    .Include(ri => ri.RawMaterial)
                    .Where(ri => recipeIds.Contains(ri.RecipeId))
                    .ToListAsync();

                foreach (var sold in soldQuantityByRecipe)
                {
                    var ingredients = ingredientsByRecipe.Where(ri => ri.RecipeId == sold.RecipeId);
                    foreach (var ingredient in ingredients)
                    {
                        cogs += ingredient.Quantity * sold.TotalQuantitySold * ingredient.RawMaterial.CostPerUnit;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to compute COGS for P&L — falling back to Revenue - Expenses only.");
            cogs = 0;
            cogsIncluded = false;
        }

        var netProfit = cogsIncluded ? revenue - expenses - cogs : revenue - expenses;

        return new ProfitAndLossDto
        {
            Revenue      = revenue,
            Expenses     = expenses,
            Cogs         = cogs,
            CogsIncluded = cogsIncluded,
            NetProfit    = netProfit
        };
    }

    public async Task<BalanceSheetSnapshotDto> GetBalanceSheetSnapshotAsync(int? branchId)
    {
        var db = _dbContextAccessor.GetDbContext();

        // Cash-on-hand estimate = net cash inflow to date (all-time cash orders minus all-time cash-relevant
        // outflows). This is a rough proxy, not a real cash-account balance.
        var cashOrdersQuery = db.Set<Order>()
            .Where(o => o.IsDeleted == false && o.PaymentStatus == PaymentStatus.PAID.ToString() && o.PaymentMethod == CashPaymentMethod);
        if (branchId.HasValue) cashOrdersQuery = cashOrdersQuery.Where(o => o.BranchId == branchId.Value);
        var totalCashIn = await cashOrdersQuery.SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

        var expensesQuery = db.Set<Expense>()
            .Where(e => e.IsDeleted == false && e.Status == ExpenseStatus.APPROVED.ToString());
        if (branchId.HasValue) expensesQuery = expensesQuery.Where(e => e.BranchId == branchId.Value);
        var totalExpenses = await expensesQuery.SumAsync(e => (decimal?)e.Amount) ?? 0;

        var purchasePaymentsQuery = db.Set<PurchaseOrder>()
            .Where(p => p.IsDeleted == false && p.Status != PurchaseOrderStatus.CANCELLED.ToString());
        if (branchId.HasValue) purchasePaymentsQuery = purchasePaymentsQuery.Where(p => p.BranchId == branchId.Value);
        var totalPurchasePaid = await purchasePaymentsQuery.SumAsync(p => (decimal?)p.PaidAmount) ?? 0;

        var cashOnHandEstimate = totalCashIn - totalExpenses - totalPurchasePaid;

        // Inventory value = sum(RawMaterial.CurrentStock * CostPerUnit).
        var rawMaterialsQuery = db.Set<RawMaterial>().Where(rm => rm.IsDeleted == false);
        if (branchId.HasValue) rawMaterialsQuery = rawMaterialsQuery.Where(rm => rm.BranchId == branchId.Value);
        var inventoryValue = await rawMaterialsQuery.SumAsync(rm => (decimal?)(rm.CurrentStock * rm.CostPerUnit)) ?? 0;

        // Liabilities = sum of all suppliers' outstanding dues (TotalAmount - PaidAmount across non-cancelled POs),
        // reusing the same aggregate SupplierService.GetDueAsync computes per-supplier, across ALL suppliers.
        var duePurchaseOrdersQuery = db.Set<PurchaseOrder>()
            .Where(p => p.IsDeleted == false && p.Status != PurchaseOrderStatus.CANCELLED.ToString());
        if (branchId.HasValue) duePurchaseOrdersQuery = duePurchaseOrdersQuery.Where(p => p.BranchId == branchId.Value);
        var supplierLiabilities = await duePurchaseOrdersQuery.SumAsync(p => (decimal?)(p.TotalAmount - p.PaidAmount)) ?? 0;

        return new BalanceSheetSnapshotDto
        {
            CashOnHandEstimate  = cashOnHandEstimate,
            InventoryValue      = inventoryValue,
            TotalAssets         = cashOnHandEstimate + inventoryValue,
            SupplierLiabilities = supplierLiabilities,
            TotalLiabilities    = supplierLiabilities
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private static IQueryable<Order> PaidOrdersQuery(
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

    private static async Task<List<LedgerRowDto>> GetApprovedExpenseRowsAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var query = db.Set<Expense>()
            .Include(e => e.ExpenseCategory)
            .Where(e => e.IsDeleted == false
                        && e.Status == ExpenseStatus.APPROVED.ToString()
                        && e.ExpenseDate >= dateFrom && e.ExpenseDate <= dateTo);

        if (branchId.HasValue) query = query.Where(e => e.BranchId == branchId.Value);

        var expenses = await query.ToListAsync();

        return expenses.Select(e => new LedgerRowDto
        {
            Date        = e.ExpenseDate,
            Description = $"{e.ExpenseCategory.Name}{(string.IsNullOrWhiteSpace(e.Description) ? "" : " — " + e.Description)}",
            Type        = "OUTFLOW",
            Source      = "Expense",
            Inflow      = 0,
            Outflow     = e.Amount
        }).ToList();
    }

    private static async Task<List<LedgerRowDto>> GetPurchaseOrderPaymentRowsAsync(
        Microsoft.EntityFrameworkCore.DbContext db, int? branchId, DateTime dateFrom, DateTime dateTo)
    {
        var query = db.Set<PurchaseOrder>()
            .Where(p => p.IsDeleted == false
                        && p.PaidAmount > 0
                        && p.OrderDate >= dateFrom && p.OrderDate <= dateTo);

        if (branchId.HasValue) query = query.Where(p => p.BranchId == branchId.Value);

        var purchaseOrders = await query.ToListAsync();

        return purchaseOrders.Select(p => new LedgerRowDto
        {
            Date        = p.OrderDate,
            Description = $"Purchase {p.PurchaseOrderNumber}",
            Type        = "OUTFLOW",
            Source      = "PurchaseOrder",
            Inflow      = 0,
            Outflow     = p.PaidAmount
        }).ToList();
    }

    private static T BuildLedger<T>(List<LedgerRowDto> rows) where T : new()
    {
        var sorted = rows.OrderBy(r => r.Date).ToList();
        decimal running = 0;
        foreach (var row in sorted)
        {
            running += row.Inflow - row.Outflow;
            row.RunningBalance = running;
        }

        var totalInflow  = sorted.Sum(r => r.Inflow);
        var totalOutflow = sorted.Sum(r => r.Outflow);

        object result = typeof(T) == typeof(CashBookDto)
            ? new CashBookDto { Rows = sorted, TotalInflow = totalInflow, TotalOutflow = totalOutflow, ClosingBalance = running }
            : new BankBookDto { Rows = sorted, TotalInflow = totalInflow, TotalOutflow = totalOutflow, ClosingBalance = running };

        return (T)result;
    }
}
