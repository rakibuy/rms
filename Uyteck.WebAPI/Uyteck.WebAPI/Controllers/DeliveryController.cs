// ============================================
// DeliveryController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Delivery;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/deliveries")]
[Authorize]
public class DeliveryController : ControllerBase
{
    private readonly IDeliveryService _deliveryService;
    private readonly ILogger<DeliveryController> _logger;

    public DeliveryController(IDeliveryService deliveryService, ILogger<DeliveryController> logger)
    {
        _deliveryService = deliveryService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> GetById(int id)
    {
        try
        {
            var item = await _deliveryService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
            }

            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving delivery {Id}", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error retrieving delivery",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<DeliveryDto>>>> GetPaged([FromBody] DeliveryFilterDto filter)
    {
        try
        {
            var result = await _deliveryService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<DeliveryDto>> { Success = true, Message = "Deliveries retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged deliveries");
            return BadRequest(new ApiResponse<PagedResult<DeliveryDto>>
            {
                Success = false,
                Message = "Error retrieving deliveries",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/assign")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> Assign(int id, [FromBody] AssignDeliveryDto dto)
    {
        try
        {
            var item = await _deliveryService.AssignAsync(id, dto.DeliveryPersonId);
            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery assigned successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning delivery {Id}", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error assigning delivery",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/pickup")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> MarkPickedUp(int id)
    {
        try
        {
            var item = await _deliveryService.MarkPickedUpAsync(id);
            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery marked as picked up", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking delivery {Id} picked up", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error marking delivery as picked up",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/on-the-way")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> MarkOnTheWay(int id)
    {
        try
        {
            var item = await _deliveryService.MarkOnTheWayAsync(id);
            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery marked as on the way", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking delivery {Id} on the way", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error marking delivery as on the way",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/location")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> UpdateLocation(int id, [FromBody] UpdateDeliveryLocationDto dto)
    {
        try
        {
            var item = await _deliveryService.UpdateLocationAsync(id, dto.Latitude, dto.Longitude);
            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery location updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating location for delivery {Id}", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error updating delivery location",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/deliver")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> MarkDelivered(int id, [FromBody] MarkDeliveredDto dto)
    {
        try
        {
            var item = await _deliveryService.MarkDeliveredAsync(id, dto.ProofOfDeliveryImageUrl, dto.ProofOfDeliveryNotes);
            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery marked as delivered", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking delivery {Id} delivered", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error marking delivery as delivered",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/fail")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryDto>>> MarkFailed(int id, [FromBody] MarkFailedDto dto)
    {
        try
        {
            var item = await _deliveryService.MarkFailedAsync(id, dto.FailureReason);
            return Ok(new ApiResponse<DeliveryDto> { Success = true, Message = "Delivery marked as failed", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryDto> { Success = false, Message = "Delivery not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking delivery {Id} failed", id);
            return BadRequest(new ApiResponse<DeliveryDto>
            {
                Success = false,
                Message = "Error marking delivery as failed",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
