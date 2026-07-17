// ============================================================
// accounting-report.models.ts – mirrors backend AccountingReport DTOs
// ============================================================

export interface IncomeByDayDto {
    date: string;
    amount: number;
}

export interface IncomeByPaymentMethodDto {
    paymentMethod: string;
    amount: number;
}

export interface IncomeSummaryDto {
    totalIncome: number;
    byDay: IncomeByDayDto[];
    byPaymentMethod: IncomeByPaymentMethodDto[];
}

export interface LedgerRowDto {
    date: string;
    description: string;
    type: string;   // INFLOW | OUTFLOW
    source: string;  // Order | Expense | PurchaseOrder
    inflow: number;
    outflow: number;
    runningBalance: number;
}

export interface CashBookDto {
    rows: LedgerRowDto[];
    totalInflow: number;
    totalOutflow: number;
    closingBalance: number;
    notes: string;
}

export interface BankBookDto {
    rows: LedgerRowDto[];
    totalInflow: number;
    totalOutflow: number;
    closingBalance: number;
    notes: string;
}

export interface ProfitAndLossDto {
    revenue: number;
    expenses: number;
    cogs: number;
    cogsIncluded: boolean;
    netProfit: number;
    notes: string;
}

export interface BalanceSheetSnapshotDto {
    cashOnHandEstimate: number;
    inventoryValue: number;
    totalAssets: number;
    supplierLiabilities: number;
    totalLiabilities: number;
    isApproximate: boolean;
    notes: string;
}

export interface AccountingReportFilter {
    branchId?: number | null;
    dateFrom: string;
    dateTo: string;
}
