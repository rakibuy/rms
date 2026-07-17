// ============================================
// TaxRuleController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.TaxRule;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/tax-rules")]
[Authorize]
public class TaxRuleController : ControllerBase
{
    private readonly ITaxRuleService _taxRuleService;
    private readonly ILogger<TaxRuleController> _logger;

    public TaxRuleController(ITaxRuleService taxRuleService, ILogger<TaxRuleController> logger)
    {
        _taxRuleService = taxRuleService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<TaxRuleDto>>> GetById(int id)
    {
        try
        {
            var item = await _taxRuleService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<TaxRuleDto> { Success = false, Message = "Tax rule not found" });
            }

            return Ok(new ApiResponse<TaxRuleDto> { Success = true, Message = "Tax rule retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tax rule {Id}", id);
            return BadRequest(new ApiResponse<TaxRuleDto> { Success = false, Message = "Error retrieving tax rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<TaxRuleDto>>>> GetAll([FromQuery] int? branchId)
    {
        try
        {
            var items = await _taxRuleService.GetAllAsync(branchId);
            return Ok(new ApiResponse<List<TaxRuleDto>> { Success = true, Message = "Tax rules retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tax rules");
            return BadRequest(new ApiResponse<List<TaxRuleDto>> { Success = false, Message = "Error retrieving tax rules", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<TaxRuleDto>>> Create([FromBody] CreateTaxRuleDto dto)
    {
        try
        {
            var item = await _taxRuleService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<TaxRuleDto> { Success = true, Message = "Tax rule created successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<TaxRuleDto> { Success = false, Message = "Branch not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TaxRuleDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating tax rule");
            return BadRequest(new ApiResponse<TaxRuleDto> { Success = false, Message = "Error creating tax rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<TaxRuleDto>>> Update(int id, [FromBody] CreateTaxRuleDto dto)
    {
        try
        {
            var item = await _taxRuleService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<TaxRuleDto> { Success = true, Message = "Tax rule updated successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<TaxRuleDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TaxRuleDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating tax rule {Id}", id);
            return BadRequest(new ApiResponse<TaxRuleDto> { Success = false, Message = "Error updating tax rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _taxRuleService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Tax rule not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Tax rule deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting tax rule {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting tax rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("compute")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ComputeTaxResultDto>>> Compute([FromBody] ComputeTaxDto dto)
    {
        try
        {
            var result = await _taxRuleService.ComputeAsync(dto);
            return Ok(new ApiResponse<ComputeTaxResultDto> { Success = true, Message = "Tax computed successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error computing tax");
            return BadRequest(new ApiResponse<ComputeTaxResultDto> { Success = false, Message = "Error computing tax", Errors = new List<string> { ex.Message } });
        }
    }
}
