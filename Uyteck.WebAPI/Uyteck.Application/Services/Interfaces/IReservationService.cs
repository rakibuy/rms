using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Reservation;

namespace Uyteck.Application.Services.Interfaces;

public interface IReservationService
{
    Task<ReservationDto?> GetByIdAsync(int id);
    Task<PagedResult<ReservationDto>> GetPagedAsync(ReservationFilterDto filter);
    Task<List<ReservationDto>> GetAllWithoutPaginationAsync();
    Task<ReservationDto> CreateAsync(CreateReservationDto dto);
    Task<ReservationDto> UpdateAsync(int id, CreateReservationDto dto);
    Task<bool> DeleteAsync(int id);

    Task<ReservationDto> UpdateStatusAsync(int id, UpdateReservationStatusDto dto);
}
