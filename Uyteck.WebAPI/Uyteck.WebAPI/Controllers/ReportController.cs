// ============================================
// ReportController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Report;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

/// <summary>Read-only reporting endpoints over existing transactional data — no writes happen here.
/// Gated behind VIEW_REPORTS (mirrors AccountingReportController).</summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<ReportController> _logger;

    public ReportController(IReportService reportService, ILogger<ReportController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    [HttpGet("sales")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<SalesReportDto>>> GetSalesReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo,
        [FromQuery] SalesGroupBy groupBy = SalesGroupBy.DAILY)
    {
        try
        {
            var result = await _reportService.GetSalesReportAsync(branchId, dateFrom, dateTo, groupBy);
            return Ok(new ApiResponse<SalesReportDto> { Success = true, Message = "Sales report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving sales report");
            return BadRequest(new ApiResponse<SalesReportDto> { Success = false, Message = "Error retrieving sales report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("inventory")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<InventoryReportDto>>> GetInventoryReport([FromQuery] int? branchId)
    {
        try
        {
            var result = await _reportService.GetInventoryReportAsync(branchId);
            return Ok(new ApiResponse<InventoryReportDto> { Success = true, Message = "Inventory report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving inventory report");
            return BadRequest(new ApiResponse<InventoryReportDto> { Success = false, Message = "Error retrieving inventory report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("customers")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<CustomerReportDto>>> GetCustomerReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetCustomerReportAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<CustomerReportDto> { Success = true, Message = "Customer report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customer report");
            return BadRequest(new ApiResponse<CustomerReportDto> { Success = false, Message = "Error retrieving customer report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("employees")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<EmployeeReportDto>>> GetEmployeeReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetEmployeeReportAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<EmployeeReportDto> { Success = true, Message = "Employee report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving employee report");
            return BadRequest(new ApiResponse<EmployeeReportDto> { Success = false, Message = "Error retrieving employee report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("vat-tax")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<VatTaxReportDto>>> GetVatTaxReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetVatTaxReportAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<VatTaxReportDto> { Success = true, Message = "VAT/Tax report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving VAT/tax report");
            return BadRequest(new ApiResponse<VatTaxReportDto> { Success = false, Message = "Error retrieving VAT/tax report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("purchases")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<PurchaseReportDto>>> GetPurchaseReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetPurchaseReportAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<PurchaseReportDto> { Success = true, Message = "Purchase report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving purchase report");
            return BadRequest(new ApiResponse<PurchaseReportDto> { Success = false, Message = "Error retrieving purchase report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("kitchen")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<KitchenReportDto>>> GetKitchenReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetKitchenReportAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<KitchenReportDto> { Success = true, Message = "Kitchen report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving kitchen report");
            return BadRequest(new ApiResponse<KitchenReportDto> { Success = false, Message = "Error retrieving kitchen report", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("delivery")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<DeliveryReportDto>>> GetDeliveryReport(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetDeliveryReportAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<DeliveryReportDto> { Success = true, Message = "Delivery report retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving delivery report");
            return BadRequest(new ApiResponse<DeliveryReportDto> { Success = false, Message = "Error retrieving delivery report", Errors = new List<string> { ex.Message } });
        }
    }
}
