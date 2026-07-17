// ============================================
// StockTransferController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.StockTransfer;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/stock-transfers")]
[Authorize]
public class StockTransferController : ControllerBase
{
    private readonly IStockTransferService _stockTransferService;
    private readonly ILogger<StockTransferController> _logger;

    public StockTransferController(IStockTransferService stockTransferService, ILogger<StockTransferController> logger)
    {
        _stockTransferService = stockTransferService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<StockTransferDto>>> GetById(int id)
    {
        try
        {
            var item = await _stockTransferService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<StockTransferDto> { Success = false, Message = "Stock transfer not found" });
            }

            return Ok(new ApiResponse<StockTransferDto> { Success = true, Message = "Stock transfer retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving stock transfer {Id}", id);
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = "Error retrieving stock transfer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<StockTransferDto>>>> GetPaged([FromBody] StockTransferFilterDto filter)
    {
        try
        {
            var result = await _stockTransferService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<StockTransferDto>> { Success = true, Message = "Stock transfers retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged stock transfers");
            return BadRequest(new ApiResponse<PagedResult<StockTransferDto>> { Success = false, Message = "Error retrieving stock transfers", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<StockTransferDto>>> Create([FromBody] CreateStockTransferDto dto)
    {
        try
        {
            var item = await _stockTransferService.CreateAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<StockTransferDto> { Success = true, Message = "Stock transfer requested successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating stock transfer");
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = "Error creating stock transfer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/approve")]
    [RequirePermission(PermissionType.APPROVE)]
    public async Task<ActionResult<ApiResponse<StockTransferDto>>> Approve(int id)
    {
        try
        {
            var item = await _stockTransferService.ApproveAsync(id, CurrentUserId);
            return Ok(new ApiResponse<StockTransferDto> { Success = true, Message = "Stock transfer approved successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving stock transfer {Id}", id);
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = "Error approving stock transfer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/ship")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<StockTransferDto>>> Ship(int id)
    {
        try
        {
            var item = await _stockTransferService.ShipAsync(id);
            return Ok(new ApiResponse<StockTransferDto> { Success = true, Message = "Stock transfer shipped successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error shipping stock transfer {Id}", id);
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = "Error shipping stock transfer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/receive")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<StockTransferDto>>> Receive(int id)
    {
        try
        {
            var item = await _stockTransferService.ReceiveAsync(id);
            return Ok(new ApiResponse<StockTransferDto> { Success = true, Message = "Stock transfer received successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error receiving stock transfer {Id}", id);
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = "Error receiving stock transfer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<StockTransferDto>>> Cancel(int id)
    {
        try
        {
            var item = await _stockTransferService.CancelAsync(id);
            return Ok(new ApiResponse<StockTransferDto> { Success = true, Message = "Stock transfer cancelled successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling stock transfer {Id}", id);
            return BadRequest(new ApiResponse<StockTransferDto> { Success = false, Message = "Error cancelling stock transfer", Errors = new List<string> { ex.Message } });
        }
    }
}
