// ============================================
// JournalEntryController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.JournalEntry;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/journal-entries")]
[Authorize]
public class JournalEntryController : ControllerBase
{
    private readonly IJournalEntryService _journalEntryService;
    private readonly ILogger<JournalEntryController> _logger;

    public JournalEntryController(IJournalEntryService journalEntryService, ILogger<JournalEntryController> logger)
    {
        _journalEntryService = journalEntryService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> GetById(int id)
    {
        try
        {
            var item = await _journalEntryService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<JournalEntryDto> { Success = false, Message = "Journal entry not found" });
            }

            return Ok(new ApiResponse<JournalEntryDto> { Success = true, Message = "Journal entry retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving journal entry {Id}", id);
            return BadRequest(new ApiResponse<JournalEntryDto> { Success = false, Message = "Error retrieving journal entry", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<JournalEntryDto>>>> GetPaged([FromBody] JournalEntryFilterDto filter)
    {
        try
        {
            var result = await _journalEntryService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<JournalEntryDto>> { Success = true, Message = "Journal entries retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged journal entries");
            return BadRequest(new ApiResponse<PagedResult<JournalEntryDto>> { Success = false, Message = "Error retrieving journal entries", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> Create([FromBody] CreateJournalEntryDto dto)
    {
        try
        {
            var item = await _journalEntryService.CreateAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<JournalEntryDto> { Success = true, Message = "Journal entry created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<JournalEntryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating journal entry");
            return BadRequest(new ApiResponse<JournalEntryDto> { Success = false, Message = "Error creating journal entry", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("trial-balance")]
    [RequirePermission(PermissionType.VIEW_REPORTS)]
    public async Task<ActionResult<ApiResponse<TrialBalanceDto>>> GetTrialBalance()
    {
        try
        {
            var result = await _journalEntryService.GetTrialBalanceAsync();
            return Ok(new ApiResponse<TrialBalanceDto> { Success = true, Message = "Trial balance retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving trial balance");
            return BadRequest(new ApiResponse<TrialBalanceDto> { Success = false, Message = "Error retrieving trial balance", Errors = new List<string> { ex.Message } });
        }
    }
}
