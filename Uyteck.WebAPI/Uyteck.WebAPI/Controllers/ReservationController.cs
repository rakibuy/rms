// ============================================
// ReservationController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Reservation;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
public class ReservationController : ControllerBase
{
    private readonly IReservationService _reservationService;
    private readonly ILogger<ReservationController> _logger;

    public ReservationController(IReservationService reservationService, ILogger<ReservationController> logger)
    {
        _reservationService = reservationService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> GetById(int id)
    {
        try
        {
            var reservation = await _reservationService.GetByIdAsync(id);
            if (reservation == null)
            {
                return NotFound(new ApiResponse<ReservationDto>
                {
                    Success = false,
                    Message = "Reservation not found"
                });
            }

            return Ok(new ApiResponse<ReservationDto>
            {
                Success = true,
                Message = "Reservation retrieved successfully",
                Data = reservation
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving reservation {ReservationId}", id);
            return BadRequest(new ApiResponse<ReservationDto>
            {
                Success = false,
                Message = "Error retrieving reservation",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<ReservationDto>>>> GetAll()
    {
        try
        {
            var reservations = await _reservationService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<ReservationDto>>
            {
                Success = true,
                Message = "Reservations retrieved successfully",
                Data = reservations
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving reservations");
            return BadRequest(new ApiResponse<List<ReservationDto>>
            {
                Success = false,
                Message = "Error retrieving reservations",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<ReservationDto>>>> GetPaged([FromBody] ReservationFilterDto filter)
    {
        try
        {
            var result = await _reservationService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<ReservationDto>>
            {
                Success = true,
                Message = "Reservations retrieved successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged reservations");
            return BadRequest(new ApiResponse<PagedResult<ReservationDto>>
            {
                Success = false,
                Message = "Error retrieving reservations",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> Create([FromBody] CreateReservationDto dto)
    {
        try
        {
            var reservation = await _reservationService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = reservation.Id },
                new ApiResponse<ReservationDto>
                {
                    Success = true,
                    Message = "Reservation created successfully",
                    Data = reservation
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ReservationDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating reservation");
            return BadRequest(new ApiResponse<ReservationDto>
            {
                Success = false,
                Message = "Error creating reservation",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> Update(int id, [FromBody] CreateReservationDto dto)
    {
        try
        {
            var reservation = await _reservationService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<ReservationDto>
            {
                Success = true,
                Message = "Reservation updated successfully",
                Data = reservation
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ReservationDto>
            {
                Success = false,
                Message = "Reservation not found"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ReservationDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating reservation {ReservationId}", id);
            return BadRequest(new ApiResponse<ReservationDto>
            {
                Success = false,
                Message = "Error updating reservation",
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
            var result = await _reservationService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Reservation not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Reservation deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting reservation {ReservationId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting reservation",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPatch("{id}/status")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> UpdateStatus(int id, [FromBody] UpdateReservationStatusDto dto)
    {
        try
        {
            var reservation = await _reservationService.UpdateStatusAsync(id, dto);
            return Ok(new ApiResponse<ReservationDto>
            {
                Success = true,
                Message = "Reservation status updated successfully",
                Data = reservation
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ReservationDto> { Success = false, Message = "Reservation not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ReservationDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating reservation status {ReservationId}", id);
            return BadRequest(new ApiResponse<ReservationDto>
            {
                Success = false,
                Message = "Error updating reservation status",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
