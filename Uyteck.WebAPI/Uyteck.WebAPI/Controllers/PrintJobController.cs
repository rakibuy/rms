// ============================================
// PrintJobController.cs
// Read-only audit view — PrintJob rows are created only from internal hooks
// (OrderService.SendToKitchenAsync / CheckoutAsync), never directly via this controller.
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PrintJob;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/print-jobs")]
[Authorize]
public class PrintJobController : ControllerBase
{
    private readonly IPrintJobService _printJobService;
    private readonly ILogger<PrintJobController> _logger;

    public PrintJobController(IPrintJobService printJobService, ILogger<PrintJobController> logger)
    {
        _printJobService = printJobService;
        _logger = logger;
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<PrintJobDto>>>> GetPaged([FromBody] PrintJobFilterDto filter)
    {
        try
        {
            var result = await _printJobService.GetHistoryAsync(filter);
            return Ok(new ApiResponse<PagedResult<PrintJobDto>> { Success = true, Message = "Print jobs retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged print jobs");
            return BadRequest(new ApiResponse<PagedResult<PrintJobDto>> { Success = false, Message = "Error retrieving print jobs", Errors = new List<string> { ex.Message } });
        }
    }
}
