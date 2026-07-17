using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.AppSetting;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

/// <summary>
/// Key-value application settings — runtime configuration without redeployment.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppSettingController : ControllerBase
{
    private readonly IAppSettingService _service;
    private readonly ILogger<AppSettingController> _logger;

    public AppSettingController(IAppSettingService service, ILogger<AppSettingController> logger)
    {
        _service = service;
        _logger  = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    // ── GET list ──────────────────────────────────────────────────────────────

    [HttpPost("list")]
    public async Task<ActionResult<ApiResponse<PagedResult<AppSettingDto>>>> GetPaged(
        [FromBody] AppSettingFilterDto filter)
    {
        try
        {
            var result = await _service.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<AppSettingDto>> { Success = true, Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving app settings");
            return BadRequest(new ApiResponse<PagedResult<AppSettingDto>> { Success = false, Message = ex.Message });
        }
    }

    // ── GET categories (for filter dropdown) ──────────────────────────────────

    [HttpGet("categories")]
    public async Task<ActionResult<ApiResponse<List<string>>>> GetCategories()
    {
        var cats = await _service.GetCategoriesAsync();
        return Ok(new ApiResponse<List<string>> { Success = true, Data = cats });
    }

    // ── GET by id ─────────────────────────────────────────────────────────────

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<AppSettingDto>>> GetById(int id)
    {
        var item = await _service.GetByIdAsync(id);
        if (item == null)
            return NotFound(new ApiResponse<AppSettingDto> { Success = false, Message = "Setting not found" });

        return Ok(new ApiResponse<AppSettingDto> { Success = true, Data = item });
    }

    // ── Upsert (create or update by key) ─────────────────────────────────────

    [HttpPost]
    public async Task<ActionResult<ApiResponse<AppSettingDto>>> Upsert([FromBody] UpsertAppSettingDto dto)
    {
        try
        {
            var result = await _service.UpsertAsync(dto, CurrentUserId);
            return Ok(new ApiResponse<AppSettingDto>
            {
                Success = true,
                Message = "Setting saved successfully",
                Data    = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<AppSettingDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving app setting");
            return BadRequest(new ApiResponse<AppSettingDto> { Success = false, Message = "Error saving setting" });
        }
    }

    // ── Delete ────────────────────────────────────────────────────────────────

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _service.DeleteAsync(id);
            if (!result)
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Setting not found" });

            return Ok(new ApiResponse<bool> { Success = true, Data = true });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting app setting {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting setting" });
        }
    }
}
