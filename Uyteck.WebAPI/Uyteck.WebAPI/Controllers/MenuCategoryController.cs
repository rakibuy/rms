using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Menu;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/menu-categories")]
[Authorize]
public class MenuCategoryController : ControllerBase
{
    private readonly IMenuCategoryService _svc;
    private readonly ILogger<MenuCategoryController> _logger;

    public MenuCategoryController(IMenuCategoryService svc, ILogger<MenuCategoryController> logger)
    {
        _svc    = svc;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<MenuCategoryDto>>>> GetAll()
    {
        var data = await _svc.GetAllAsync();
        return Ok(new ApiResponse<List<MenuCategoryDto>> { Success = true, Data = data, Message = "Retrieved successfully" });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<MenuCategoryDto>>> GetById(int id)
    {
        var data = await _svc.GetByIdAsync(id);
        if (data == null)
            return NotFound(new ApiResponse<MenuCategoryDto> { Success = false, Message = "Category not found" });
        return Ok(new ApiResponse<MenuCategoryDto> { Success = true, Data = data });
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<MenuCategoryDto>>> Create([FromBody] CreateMenuCategoryDto dto)
    {
        try
        {
            var result = await _svc.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id },
                new ApiResponse<MenuCategoryDto> { Success = true, Data = result, Message = "Created successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating menu category");
            return BadRequest(new ApiResponse<MenuCategoryDto> { Success = false, Message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<MenuCategoryDto>>> Update(int id, [FromBody] UpdateMenuCategoryDto dto)
    {
        try
        {
            var result = await _svc.UpdateAsync(id, dto);
            if (result == null)
                return NotFound(new ApiResponse<MenuCategoryDto> { Success = false, Message = "Category not found" });
            return Ok(new ApiResponse<MenuCategoryDto> { Success = true, Data = result, Message = "Updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating menu category {Id}", id);
            return BadRequest(new ApiResponse<MenuCategoryDto> { Success = false, Message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        var result = await _svc.DeleteAsync(id);
        if (!result)
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Category not found" });
        return Ok(new ApiResponse<bool> { Success = true, Data = true, Message = "Deleted successfully" });
    }
}
