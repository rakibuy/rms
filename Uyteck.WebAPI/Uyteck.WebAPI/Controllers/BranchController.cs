// ============================================
// BranchController.cs
// ============================================
using Uyteck.Application.DTOs.Branch;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BranchController : ControllerBase
{
    private readonly IBranchService _branchService;
    private readonly ILogger<BranchController> _logger;

    public BranchController(IBranchService branchService, ILogger<BranchController> logger)
    {
        _branchService = branchService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> GetById(int id)
    {
        try
        {
            var branch = await _branchService.GetByIdAsync(id);
            if (branch == null)
            {
                return NotFound(new ApiResponse<BranchDto>
                {
                    Success = false,
                    Message = "Branch not found"
                });
            }

            return Ok(new ApiResponse<BranchDto>
            {
                Success = true,
                Message = "Branch retrieved successfully",
                Data = branch
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving branch {BranchId}", id);
            return BadRequest(new ApiResponse<BranchDto>
            {
                Success = false,
                Message = "Error retrieving branch",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<BranchDto>>>> GetAll()
    {
        try
        {
            var branches = await _branchService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<BranchDto>>
            {
                Success = true,
                Message = "Branches retrieved successfully",
                Data = branches
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving branches");
            return BadRequest(new ApiResponse<List<BranchDto>>
            {
                Success = false,
                Message = "Error retrieving branches",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<BranchDto>>>> GetPaged([FromBody] BranchFilterDto filter)
    {
        try
        {
            var result = await _branchService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<BranchDto>>
            {
                Success = true,
                Message = "Branches retrieved successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged branches");
            return BadRequest(new ApiResponse<PagedResult<BranchDto>>
            {
                Success = false,
                Message = "Error retrieving branches",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> Create([FromBody] CreateBranchDto dto)
    {
        try
        {
            var branch = await _branchService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = branch.Id },
                new ApiResponse<BranchDto>
                {
                    Success = true,
                    Message = "Branch created successfully",
                    Data = branch
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<BranchDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating branch");
            return BadRequest(new ApiResponse<BranchDto>
            {
                Success = false,
                Message = "Error creating branch",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> Update(int id, [FromBody] CreateBranchDto dto)
    {
        try
        {
            var branch = await _branchService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<BranchDto>
            {
                Success = true,
                Message = "Branch updated successfully",
                Data = branch
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<BranchDto>
            {
                Success = false,
                Message = "Branch not found"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<BranchDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating branch {BranchId}", id);
            return BadRequest(new ApiResponse<BranchDto>
            {
                Success = false,
                Message = "Error updating branch",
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
            var result = await _branchService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Branch not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Branch deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting branch {BranchId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting branch",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
