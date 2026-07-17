// ============================================
// TableController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Table;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/tables")]
[Authorize]
public class TableController : ControllerBase
{
    private readonly ITableService _tableService;
    private readonly ILogger<TableController> _logger;

    public TableController(ITableService tableService, ILogger<TableController> logger)
    {
        _tableService = tableService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<TableDto>>> GetById(int id)
    {
        try
        {
            var table = await _tableService.GetByIdAsync(id);
            if (table == null)
            {
                return NotFound(new ApiResponse<TableDto>
                {
                    Success = false,
                    Message = "Table not found"
                });
            }

            return Ok(new ApiResponse<TableDto>
            {
                Success = true,
                Message = "Table retrieved successfully",
                Data = table
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving table {TableId}", id);
            return BadRequest(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Error retrieving table",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<TableDto>>>> GetAll()
    {
        try
        {
            var tables = await _tableService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<TableDto>>
            {
                Success = true,
                Message = "Tables retrieved successfully",
                Data = tables
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tables");
            return BadRequest(new ApiResponse<List<TableDto>>
            {
                Success = false,
                Message = "Error retrieving tables",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<TableDto>>>> GetPaged([FromBody] TableFilterDto filter)
    {
        try
        {
            var result = await _tableService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<TableDto>>
            {
                Success = true,
                Message = "Tables retrieved successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged tables");
            return BadRequest(new ApiResponse<PagedResult<TableDto>>
            {
                Success = false,
                Message = "Error retrieving tables",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<TableDto>>> Create([FromBody] CreateTableDto dto)
    {
        try
        {
            var table = await _tableService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = table.Id },
                new ApiResponse<TableDto>
                {
                    Success = true,
                    Message = "Table created successfully",
                    Data = table
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TableDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating table");
            return BadRequest(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Error creating table",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<TableDto>>> Update(int id, [FromBody] CreateTableDto dto)
    {
        try
        {
            var table = await _tableService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<TableDto>
            {
                Success = true,
                Message = "Table updated successfully",
                Data = table
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Table not found"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TableDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating table {TableId}", id);
            return BadRequest(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Error updating table",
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
            var result = await _tableService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Table not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Table deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting table {TableId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting table",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/merge")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<TableDto>>> Merge(int id, [FromBody] MergeTableDto dto)
    {
        try
        {
            var table = await _tableService.MergeAsync(id, dto);
            return Ok(new ApiResponse<TableDto>
            {
                Success = true,
                Message = "Tables merged successfully",
                Data = table
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<TableDto> { Success = false, Message = "Table not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TableDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error merging table {TableId}", id);
            return BadRequest(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Error merging table",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/split")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<TableDto>>> Split(int id)
    {
        try
        {
            var table = await _tableService.SplitAsync(id);
            return Ok(new ApiResponse<TableDto>
            {
                Success = true,
                Message = "Table split successfully",
                Data = table
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<TableDto> { Success = false, Message = "Table not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TableDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error splitting table {TableId}", id);
            return BadRequest(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Error splitting table",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/transfer")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<TableDto>>> Transfer(int id, [FromBody] TransferTableDto dto)
    {
        try
        {
            var table = await _tableService.TransferAsync(id, dto);
            return Ok(new ApiResponse<TableDto>
            {
                Success = true,
                Message = "Table transferred successfully",
                Data = table
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<TableDto> { Success = false, Message = "Table not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<TableDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transferring table {TableId}", id);
            return BadRequest(new ApiResponse<TableDto>
            {
                Success = false,
                Message = "Error transferring table",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
