namespace Uyteck.Application.DTOs.AccountingReport;

// ── Income Summary ──────────────────────────────────────────────────────────

public class IncomeByDayDto
{
    public DateTime Date   { get; set; }
    public decimal  Amount { get; set; }
}

public class IncomeByPaymentMethodDto
{
    public string  PaymentMethod { get; set; } = null!;
    public decimal Amount        { get; set; }
}

public class IncomeSummaryDto
{
    public decimal                          TotalIncome     { get; set; }
    public List<IncomeByDayDto>             ByDay           { get; set; } = new();
    public List<IncomeByPaymentMethodDto>   ByPaymentMethod { get; set; } = new();
}

// ── Cash Book / Bank Book ───────────────────────────────────────────────────

public class LedgerRowDto
{
    public DateTime Date        { get; set; }
    public string   Description { get; set; } = null!;
    public string   Type        { get; set; } = null!; // "INFLOW" | "OUTFLOW"
    public string   Source      { get; set; } = null!; // "Order" | "Expense" | "PurchaseOrder"
    public decimal  Inflow      { get; set; }
    public decimal  Outflow     { get; set; }
    public decimal  RunningBalance { get; set; }
}

public class CashBookDto
{
    public List<LedgerRowDto> Rows           { get; set; } = new();
    public decimal            TotalInflow    { get; set; }
    public decimal            TotalOutflow   { get; set; }
    public decimal            ClosingBalance { get; set; }

    /// <summary>Simplification notice: PurchaseOrder payments have no cash/bank split in this schema,
    /// so ALL purchase-order payments are treated as a single undifferentiated outflow list and are
    /// only ever included in the Cash Book (not split between Cash Book / Bank Book).</summary>
    public string Notes { get; set; } =
        "Simplification: PurchaseOrder payments are not tracked per payment-channel (cash vs bank) in this schema, " +
        "so all purchase payments are included here as a single outflow list.";
}

public class BankBookDto
{
    public List<LedgerRowDto> Rows           { get; set; } = new();
    public decimal            TotalInflow    { get; set; }
    public decimal            TotalOutflow   { get; set; }
    public decimal            ClosingBalance { get; set; }

    public string Notes { get; set; } =
        "Simplification: only Order inflows (non-cash payment methods) are represented; expense/purchase outflows " +
        "are not split between cash and bank channels in this schema and are reported in the Cash Book instead.";
}

// ── Profit & Loss ───────────────────────────────────────────────────────────

public class ProfitAndLossDto
{
    public decimal Revenue    { get; set; }
    public decimal Expenses   { get; set; }
    public decimal Cogs       { get; set; }
    public bool    CogsIncluded { get; set; }
    public decimal NetProfit  { get; set; }
    public string  Notes      { get; set; } =
        "Simplified P&L: NetProfit = Revenue (paid orders) − Expenses (approved) [− COGS if CogsIncluded]. " +
        "Not a full GAAP income statement (no accruals, depreciation, or tax provisioning).";
}

// ── Balance Sheet (lowest priority, explicitly approximate) ────────────────

public class BalanceSheetSnapshotDto
{
    public decimal CashOnHandEstimate { get; set; }
    public decimal InventoryValue     { get; set; }
    public decimal TotalAssets        { get; set; }
    public decimal SupplierLiabilities { get; set; }
    public decimal TotalLiabilities   { get; set; }
    public bool    IsApproximate      { get; set; } = true;
    public string  Notes              { get; set; } =
        "Approximate snapshot only — NOT derived from real double-entry equity tracking. " +
        "Assets = cash-on-hand estimate (net cash inflow to date) + raw-material inventory value " +
        "(CurrentStock × CostPerUnit). Liabilities = sum of all suppliers' outstanding purchase-order dues. " +
        "No fixed assets, equity, or retained-earnings tracking exists in this schema.";
}
