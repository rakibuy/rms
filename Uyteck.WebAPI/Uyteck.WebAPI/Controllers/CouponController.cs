// ============================================
// CouponController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Coupon;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/coupons")]
[Authorize]
public class CouponController : ControllerBase
{
    private readonly ICouponService _couponService;
    private readonly ILogger<CouponController> _logger;

    public CouponController(ICouponService couponService, ILogger<CouponController> logger)
    {
        _couponService = couponService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<CouponDto>>> GetById(int id)
    {
        try
        {
            var coupon = await _couponService.GetByIdAsync(id);
            if (coupon == null)
            {
                return NotFound(new ApiResponse<CouponDto> { Success = false, Message = "Coupon not found" });
            }

            return Ok(new ApiResponse<CouponDto> { Success = true, Message = "Coupon retrieved successfully", Data = coupon });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving coupon {Id}", id);
            return BadRequest(new ApiResponse<CouponDto>
            {
                Success = false,
                Message = "Error retrieving coupon",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<CouponDto>>>> GetPaged([FromBody] CouponFilterDto filter)
    {
        try
        {
            var result = await _couponService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<CouponDto>> { Success = true, Message = "Coupons retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged coupons");
            return BadRequest(new ApiResponse<PagedResult<CouponDto>>
            {
                Success = false,
                Message = "Error retrieving coupons",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<CouponDto>>> Create([FromBody] CreateCouponDto dto)
    {
        try
        {
            var coupon = await _couponService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = coupon.Id },
                new ApiResponse<CouponDto> { Success = true, Message = "Coupon created successfully", Data = coupon });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<CouponDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating coupon");
            return BadRequest(new ApiResponse<CouponDto>
            {
                Success = false,
                Message = "Error creating coupon",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<CouponDto>>> Update(int id, [FromBody] CreateCouponDto dto)
    {
        try
        {
            var coupon = await _couponService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<CouponDto> { Success = true, Message = "Coupon updated successfully", Data = coupon });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<CouponDto> { Success = false, Message = "Coupon not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<CouponDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating coupon {Id}", id);
            return BadRequest(new ApiResponse<CouponDto>
            {
                Success = false,
                Message = "Error updating coupon",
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
            var result = await _couponService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Coupon not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Coupon deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting coupon {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting coupon",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>Live validation used by the POS coupon-code input — does not record a redemption.</summary>
    [HttpPost("validate")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<CouponValidationResultDto>>> Validate([FromBody] ValidateCouponDto dto)
    {
        try
        {
            var result = await _couponService.ValidateAsync(dto.Code, dto.BranchId, dto.SubTotal, dto.CustomerId);
            return Ok(new ApiResponse<CouponValidationResultDto> { Success = true, Message = result.Message, Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating coupon {Code}", dto.Code);
            return BadRequest(new ApiResponse<CouponValidationResultDto>
            {
                Success = false,
                Message = "Error validating coupon",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
