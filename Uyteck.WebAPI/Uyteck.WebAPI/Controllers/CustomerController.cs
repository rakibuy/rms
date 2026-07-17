// ============================================
// CustomerController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Customer;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(ICustomerService customerService, ILogger<CustomerController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> GetById(int id)
    {
        try
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null)
            {
                return NotFound(new ApiResponse<CustomerDto> { Success = false, Message = "Customer not found" });
            }

            return Ok(new ApiResponse<CustomerDto> { Success = true, Message = "Customer retrieved successfully", Data = customer });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customer {Id}", id);
            return BadRequest(new ApiResponse<CustomerDto>
            {
                Success = false,
                Message = "Error retrieving customer",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<CustomerDto>>>> GetPaged([FromBody] CustomerFilterDto filter)
    {
        try
        {
            var result = await _customerService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<CustomerDto>> { Success = true, Message = "Customers retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged customers");
            return BadRequest(new ApiResponse<PagedResult<CustomerDto>>
            {
                Success = false,
                Message = "Error retrieving customers",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>Lightweight lookup for the POS customer search-and-select (search by phone, top 20 matches).</summary>
    [HttpGet("search")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<CustomerDto>>>> SearchByPhone([FromQuery] string phone)
    {
        try
        {
            var results = await _customerService.SearchByPhoneAsync(phone);
            return Ok(new ApiResponse<List<CustomerDto>> { Success = true, Message = "Customers retrieved successfully", Data = results });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching customers by phone");
            return BadRequest(new ApiResponse<List<CustomerDto>>
            {
                Success = false,
                Message = "Error searching customers",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> Create([FromBody] CreateCustomerDto dto)
    {
        try
        {
            var customer = await _customerService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = customer.Id },
                new ApiResponse<CustomerDto> { Success = true, Message = "Customer created successfully", Data = customer });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<CustomerDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating customer");
            return BadRequest(new ApiResponse<CustomerDto>
            {
                Success = false,
                Message = "Error creating customer",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> Update(int id, [FromBody] CreateCustomerDto dto)
    {
        try
        {
            var customer = await _customerService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<CustomerDto> { Success = true, Message = "Customer updated successfully", Data = customer });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<CustomerDto> { Success = false, Message = "Customer not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<CustomerDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating customer {Id}", id);
            return BadRequest(new ApiResponse<CustomerDto>
            {
                Success = false,
                Message = "Error updating customer",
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
            var result = await _customerService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Customer not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Customer deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting customer {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting customer",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("{id}/order-history")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<CustomerOrderHistoryItemDto>>>> GetOrderHistory(int id)
    {
        try
        {
            var history = await _customerService.GetOrderHistoryAsync(id);
            return Ok(new ApiResponse<List<CustomerOrderHistoryItemDto>> { Success = true, Message = "Order history retrieved successfully", Data = history });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order history for customer {Id}", id);
            return BadRequest(new ApiResponse<List<CustomerOrderHistoryItemDto>>
            {
                Success = false,
                Message = "Error retrieving order history",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("{id}/favorite-items")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<CustomerFavoriteItemDto>>>> GetFavoriteItems(int id)
    {
        try
        {
            var favorites = await _customerService.GetFavoriteItemsAsync(id);
            return Ok(new ApiResponse<List<CustomerFavoriteItemDto>> { Success = true, Message = "Favorite items retrieved successfully", Data = favorites });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving favorite items for customer {Id}", id);
            return BadRequest(new ApiResponse<List<CustomerFavoriteItemDto>>
            {
                Success = false,
                Message = "Error retrieving favorite items",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/wallet/top-up")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> TopUpWallet(int id, [FromBody] TopUpWalletDto dto)
    {
        try
        {
            var customer = await _customerService.TopUpWalletAsync(id, dto.Amount);
            return Ok(new ApiResponse<CustomerDto> { Success = true, Message = "Wallet topped up successfully", Data = customer });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<CustomerDto> { Success = false, Message = "Customer not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<CustomerDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error topping up wallet for customer {Id}", id);
            return BadRequest(new ApiResponse<CustomerDto>
            {
                Success = false,
                Message = "Error topping up wallet",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/loyalty/redeem-points")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<RedeemPointsResultDto>>> RedeemPoints(int id, [FromBody] RedeemPointsDto dto)
    {
        try
        {
            var result = await _customerService.RedeemPointsAsync(id, dto.Points);
            return Ok(new ApiResponse<RedeemPointsResultDto> { Success = true, Message = result.Message, Data = result });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<RedeemPointsResultDto> { Success = false, Message = "Customer not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<RedeemPointsResultDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error redeeming points for customer {Id}", id);
            return BadRequest(new ApiResponse<RedeemPointsResultDto>
            {
                Success = false,
                Message = "Error redeeming points",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
