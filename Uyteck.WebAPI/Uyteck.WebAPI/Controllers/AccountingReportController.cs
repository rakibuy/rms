// ============================================
// AccountingReportController.cs
// ============================================
using Uyteck.Application.DTOs.AccountingReport;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

/// <summary>Read-only aggregation reports over existing transactional data — no writes happen here.
/// Gated behind VIEW_REPORTS (mirrors other reporting-style endpoints in this codebase).</summary>
[ApiController]
[Route("api/accounting-reports")]
[Authorize]
public class AccountingReportController : ControllerBase
{
    private readonly IAccountingReportService _reportService;
    private readonly IExportService _exportService;
    private readonly ILogger<AccountingReportController> _logger;

    public AccountingReportController(IAccountingReportService reportService, IExportService exportService, ILogger<AccountingReportController> logger)
    {
        _reportService = reportService;
        _exportService = exportService;
        _logger = logger;
    }

    [HttpGet("income-summary")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<IncomeSummaryDto>>> GetIncomeSummary(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetIncomeSummaryAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<IncomeSummaryDto> { Success = true, Message = "Income summary retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving income summary");
            return BadRequest(new ApiResponse<IncomeSummaryDto> { Success = false, Message = "Error retrieving income summary", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("cash-book")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<CashBookDto>>> GetCashBook(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetCashBookAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<CashBookDto> { Success = true, Message = "Cash book retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving cash book");
            return BadRequest(new ApiResponse<CashBookDto> { Success = false, Message = "Error retrieving cash book", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("bank-book")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<BankBookDto>>> GetBankBook(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetBankBookAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<BankBookDto> { Success = true, Message = "Bank book retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving bank book");
            return BadRequest(new ApiResponse<BankBookDto> { Success = false, Message = "Error retrieving bank book", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("profit-and-loss")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<ProfitAndLossDto>>> GetProfitAndLoss(
        [FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetProfitAndLossAsync(branchId, dateFrom, dateTo);
            return Ok(new ApiResponse<ProfitAndLossDto> { Success = true, Message = "Profit & loss retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving profit and loss");
            return BadRequest(new ApiResponse<ProfitAndLossDto> { Success = false, Message = "Error retrieving profit and loss", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("balance-sheet-snapshot")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<BalanceSheetSnapshotDto>>> GetBalanceSheetSnapshot([FromQuery] int? branchId)
    {
        try
        {
            var result = await _reportService.GetBalanceSheetSnapshotAsync(branchId);
            return Ok(new ApiResponse<BalanceSheetSnapshotDto> { Success = true, Message = "Balance sheet snapshot retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving balance sheet snapshot");
            return BadRequest(new ApiResponse<BalanceSheetSnapshotDto> { Success = false, Message = "Error retrieving balance sheet snapshot", Errors = new List<string> { ex.Message } });
        }
    }

    // ── Excel exports (Phase 13) — reuses the existing ClosedXML-based IExportService, same pattern as
    // every other export in this codebase (e.g. UserController's Excel export). Each export flattens the
    // report's list-shaped rows via ExportToExcel<T>(List<T>, sheetName, title); reflection-based, so no
    // new Excel-generation code is introduced. ────────────────────────────────────────────────────────

    [HttpGet("income-summary/export")]
    [RequirePermission(PermissionType.EXPORT)]
    public async Task<IActionResult> ExportIncomeSummary([FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetIncomeSummaryAsync(branchId, dateFrom, dateTo);
            var bytes = _exportService.ExportToExcel(result.ByDay, "Income By Day", $"Income Summary (Total: {result.TotalIncome:N2})");
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"income-summary-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting income summary");
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Error exporting income summary", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("cash-book/export")]
    [RequirePermission(PermissionType.EXPORT)]
    public async Task<IActionResult> ExportCashBook([FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetCashBookAsync(branchId, dateFrom, dateTo);
            var bytes = _exportService.ExportToExcel(result.Rows, "Cash Book", $"Cash Book (Closing Balance: {result.ClosingBalance:N2})");
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"cash-book-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting cash book");
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Error exporting cash book", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("profit-and-loss/export")]
    [RequirePermission(PermissionType.EXPORT)]
    public async Task<IActionResult> ExportProfitAndLoss([FromQuery] int? branchId, [FromQuery] DateTime dateFrom, [FromQuery] DateTime dateTo)
    {
        try
        {
            var result = await _reportService.GetProfitAndLossAsync(branchId, dateFrom, dateTo);
            // ProfitAndLossDto is a single object (no list) — wrap it in a 1-row list so ExportToExcel<T>'s
            // reflection-based column layout still applies cleanly.
            var bytes = _exportService.ExportToExcel(new List<ProfitAndLossDto> { result }, "Profit & Loss", "Profit & Loss Statement");
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"profit-and-loss-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting profit and loss");
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Error exporting profit and loss", Errors = new List<string> { ex.Message } });
        }
    }
}
