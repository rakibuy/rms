using Uyteck.Application.DTOs.Report;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>Read-only aggregation reports over existing transactional tables — no writes happen here.
/// Mirrors the simplification/notes pattern established by IAccountingReportService.</summary>
public interface IReportService
{
    Task<SalesReportDto> GetSalesReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo, SalesGroupBy groupBy);

    /// <summary>Reused directly by DashboardController so the "Top Selling Items" widget doesn't duplicate
    /// the underlying query logic.</summary>
    Task<List<TopSellingItemDto>> GetTopSellingItemsAsync(int? branchId, DateTime dateFrom, DateTime dateTo, int take = 5);

    /// <summary>Reused directly by DashboardController for the "Peak Hours" chart.</summary>
    Task<List<PeakHourDto>> GetPeakHoursAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    Task<InventoryReportDto> GetInventoryReportAsync(int? branchId);

    Task<CustomerReportDto> GetCustomerReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    Task<EmployeeReportDto> GetEmployeeReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    Task<VatTaxReportDto> GetVatTaxReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    Task<PurchaseReportDto> GetPurchaseReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    Task<KitchenReportDto> GetKitchenReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo);

    Task<DeliveryReportDto> GetDeliveryReportAsync(int? branchId, DateTime dateFrom, DateTime dateTo);
}
