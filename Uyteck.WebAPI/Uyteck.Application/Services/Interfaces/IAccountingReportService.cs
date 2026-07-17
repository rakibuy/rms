using Uyteck.Application.DTOs.AccountingReport;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>Read-only aggregation reports over existing transactional data (Order, Expense, PurchaseOrder,
/// RawMaterial). Does not write anything — no new bookkeeping rows are created by these queries.</summary>
public interface IAccountingReportService
{
    Task<IncomeSummaryDto> GetIncomeSummaryAsync(int? branchId, DateTime dateFrom, DateTime dateTo);
    Task<CashBookDto> GetCashBookAsync(int? branchId, DateTime dateFrom, DateTime dateTo);
    Task<BankBookDto> GetBankBookAsync(int? branchId, DateTime dateFrom, DateTime dateTo);
    Task<ProfitAndLossDto> GetProfitAndLossAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    /// <summary>Best-effort approximate snapshot — NOT derived from real double-entry equity tracking.
    /// See BalanceSheetSnapshotDto.Notes for the exact simplifications applied.</summary>
    Task<BalanceSheetSnapshotDto> GetBalanceSheetSnapshotAsync(int? branchId);
}
