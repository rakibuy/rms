// ============================================
// PrinterController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Printer;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/printers")]
[Authorize]
public class PrinterController : ControllerBase
{
    private readonly IPrinterService _printerService;
    private readonly ILogger<PrinterController> _logger;

    public PrinterController(IPrinterService printerService, ILogger<PrinterController> logger)
    {
        _printerService = printerService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PrinterDto>>> GetById(int id)
    {
        try
        {
            var item = await _printerService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<PrinterDto> { Success = false, Message = "Printer not found" });
            }

            return Ok(new ApiResponse<PrinterDto> { Success = true, Message = "Printer retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving printer {Id}", id);
            return BadRequest(new ApiResponse<PrinterDto> { Success = false, Message = "Error retrieving printer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<PrinterDto>>>> GetPaged([FromBody] PrinterFilterDto filter)
    {
        try
        {
            var result = await _printerService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<PrinterDto>> { Success = true, Message = "Printers retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged printers");
            return BadRequest(new ApiResponse<PagedResult<PrinterDto>> { Success = false, Message = "Error retrieving printers", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<PrinterDto>>> Create([FromBody] CreatePrinterDto dto)
    {
        try
        {
            var item = await _printerService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<PrinterDto> { Success = true, Message = "Printer created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PrinterDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating printer");
            return BadRequest(new ApiResponse<PrinterDto> { Success = false, Message = "Error creating printer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PrinterDto>>> Update(int id, [FromBody] CreatePrinterDto dto)
    {
        try
        {
            var item = await _printerService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<PrinterDto> { Success = true, Message = "Printer updated successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<PrinterDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PrinterDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating printer {Id}", id);
            return BadRequest(new ApiResponse<PrinterDto> { Success = false, Message = "Error updating printer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _printerService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Printer not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Printer deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting printer {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting printer", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/set-default")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PrinterDto>>> SetDefault(int id)
    {
        try
        {
            var item = await _printerService.SetDefaultAsync(id);
            return Ok(new ApiResponse<PrinterDto> { Success = true, Message = "Default printer updated successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<PrinterDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting default printer {Id}", id);
            return BadRequest(new ApiResponse<PrinterDto> { Success = false, Message = "Error setting default printer", Errors = new List<string> { ex.Message } });
        }
    }
}
