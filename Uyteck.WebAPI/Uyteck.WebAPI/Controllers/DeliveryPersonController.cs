// ============================================
// DeliveryPersonController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.DeliveryPerson;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/delivery-persons")]
[Authorize]
public class DeliveryPersonController : ControllerBase
{
    private readonly IDeliveryPersonService _deliveryPersonService;
    private readonly ILogger<DeliveryPersonController> _logger;

    public DeliveryPersonController(IDeliveryPersonService deliveryPersonService, ILogger<DeliveryPersonController> logger)
    {
        _deliveryPersonService = deliveryPersonService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<DeliveryPersonDto>>> GetById(int id)
    {
        try
        {
            var item = await _deliveryPersonService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<DeliveryPersonDto> { Success = false, Message = "Delivery person not found" });
            }

            return Ok(new ApiResponse<DeliveryPersonDto> { Success = true, Message = "Delivery person retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving delivery person {Id}", id);
            return BadRequest(new ApiResponse<DeliveryPersonDto>
            {
                Success = false,
                Message = "Error retrieving delivery person",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<DeliveryPersonDto>>>> GetPaged([FromBody] DeliveryPersonFilterDto filter)
    {
        try
        {
            var result = await _deliveryPersonService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<DeliveryPersonDto>> { Success = true, Message = "Delivery persons retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged delivery persons");
            return BadRequest(new ApiResponse<PagedResult<DeliveryPersonDto>>
            {
                Success = false,
                Message = "Error retrieving delivery persons",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("available")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<DeliveryPersonDto>>>> GetAvailable([FromQuery] int branchId)
    {
        try
        {
            var items = await _deliveryPersonService.GetAvailableAsync(branchId);
            return Ok(new ApiResponse<List<DeliveryPersonDto>> { Success = true, Message = "Available delivery persons retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving available delivery persons");
            return BadRequest(new ApiResponse<List<DeliveryPersonDto>>
            {
                Success = false,
                Message = "Error retrieving available delivery persons",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<DeliveryPersonDto>>> Create([FromBody] CreateDeliveryPersonDto dto)
    {
        try
        {
            var item = await _deliveryPersonService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<DeliveryPersonDto> { Success = true, Message = "Delivery person created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryPersonDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating delivery person");
            return BadRequest(new ApiResponse<DeliveryPersonDto>
            {
                Success = false,
                Message = "Error creating delivery person",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<DeliveryPersonDto>>> Update(int id, [FromBody] CreateDeliveryPersonDto dto)
    {
        try
        {
            var item = await _deliveryPersonService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<DeliveryPersonDto> { Success = true, Message = "Delivery person updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<DeliveryPersonDto> { Success = false, Message = "Delivery person not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<DeliveryPersonDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating delivery person {Id}", id);
            return BadRequest(new ApiResponse<DeliveryPersonDto>
            {
                Success = false,
                Message = "Error updating delivery person",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _deliveryPersonService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Delivery person not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Delivery person deleted successfully", Data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting delivery person {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting delivery person",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
