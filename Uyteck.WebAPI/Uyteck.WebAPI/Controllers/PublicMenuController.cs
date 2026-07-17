// ============================================
// PublicMenuController.cs
// Unauthenticated, read-only digital menu for the QR "Scan & Order" flow.
// Intentionally has NO [Authorize] and NO RBAC — this is public by design.
// ============================================
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Public;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/public/menu")]
public class PublicMenuController : ControllerBase
{
    private readonly IPublicMenuService _publicMenuService;
    private readonly IBranchService _branchService;
    private readonly ILogger<PublicMenuController> _logger;

    public PublicMenuController(IPublicMenuService publicMenuService, IBranchService branchService, ILogger<PublicMenuController> logger)
    {
        _publicMenuService = publicMenuService;
        _branchService = branchService;
        _logger = logger;
    }

    /// <summary>Lists active branches only, reshaped to a narrow public-safe DTO (no manager/internal
    /// fields) — backs a "choose your location" step on a customer-facing site when more than one
    /// branch exists. Public — no auth. Read-only, reuses the existing IBranchService.</summary>
    [HttpGet("/api/public/branches")]
    public async Task<ActionResult<ApiResponse<List<PublicBranchDto>>>> GetBranches()
    {
        try
        {
            var branches = await _branchService.GetAllWithoutPaginationAsync();
            var publicBranches = branches
                .Where(b => b.IsActive)
                .Select(b => new PublicBranchDto { Id = b.Id, Name = b.Name, Address = b.Address, Phone = b.Phone })
                .ToList();

            return Ok(new ApiResponse<List<PublicBranchDto>> { Success = true, Message = "Branches retrieved successfully", Data = publicBranches });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving public branches");
            return BadRequest(new ApiResponse<List<PublicBranchDto>>
            {
                Success = false,
                Message = "Error retrieving branches",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>Restaurant profile info + active categories/items for a branch. Public — no auth.</summary>
    [HttpGet("{branchId}")]
    public async Task<ActionResult<ApiResponse<PublicMenuDto>>> GetMenu(int branchId)
    {
        try
        {
            var menu = await _publicMenuService.GetMenuForBranchAsync(branchId);
            if (menu == null)
            {
                return NotFound(new ApiResponse<PublicMenuDto> { Success = false, Message = "Branch not found" });
            }

            return Ok(new ApiResponse<PublicMenuDto> { Success = true, Message = "Menu retrieved successfully", Data = menu });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving public menu for branch {BranchId}", branchId);
            return BadRequest(new ApiResponse<PublicMenuDto>
            {
                Success = false,
                Message = "Error retrieving menu",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>Resolves a scanned table QR code to its branch/table-number. Public — no auth.</summary>
    [HttpGet("table/{tableId}")]
    public async Task<ActionResult<ApiResponse<PublicTableInfoDto>>> GetTableInfo(int tableId)
    {
        try
        {
            var info = await _publicMenuService.GetTableInfoAsync(tableId);
            if (info == null)
            {
                return NotFound(new ApiResponse<PublicTableInfoDto> { Success = false, Message = "Table not found" });
            }

            return Ok(new ApiResponse<PublicTableInfoDto> { Success = true, Message = "Table info retrieved successfully", Data = info });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolving public table {TableId}", tableId);
            return BadRequest(new ApiResponse<PublicTableInfoDto>
            {
                Success = false,
                Message = "Error resolving table",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
