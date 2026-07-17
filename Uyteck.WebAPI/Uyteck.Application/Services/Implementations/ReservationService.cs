using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Reservation;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class ReservationService : IReservationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ReservationService> _logger;

    private static readonly string[] ValidStatuses = Enum.GetNames(typeof(ReservationStatus));

    public ReservationService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<ReservationService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ReservationDto?> GetByIdAsync(int id)
    {
        var reservation = await _unitOfWork.Reservations.GetByIdWithDetailsAsync(id);
        return reservation == null ? null : _mapper.Map<ReservationDto>(reservation);
    }

    public async Task<PagedResult<ReservationDto>> GetPagedAsync(ReservationFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Reservations.GetPagedAsync(
            filter.Search, filter.BranchId, filter.Status,
            filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<ReservationDto>
        {
            Items = _mapper.Map<List<ReservationDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<ReservationDto>> GetAllWithoutPaginationAsync()
    {
        var (items, _) = await _unitOfWork.Reservations.GetPagedAsync(
            null, null, null, "ReservationDateTime", -1, 1, 1000);
        return _mapper.Map<List<ReservationDto>>(items);
    }

    public async Task<ReservationDto> CreateAsync(CreateReservationDto dto)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        ValidateStatus(dto.Status);

        if (dto.TableId.HasValue)
        {
            var table = await _unitOfWork.Tables.GetByIdAsync(dto.TableId.Value);
            if (table == null)
            {
                throw new InvalidOperationException("Selected table was not found");
            }
            if (table.BranchId != dto.BranchId)
            {
                throw new InvalidOperationException("Selected table does not belong to the selected branch");
            }
        }

        var reservation = _mapper.Map<Core.Entities.Reservation>(dto);
        reservation.CreatedAt = DateTime.UtcNow;
        reservation.UpdatedAt = DateTime.UtcNow;
        reservation.IsDeleted = false;

        await _unitOfWork.Reservations.AddAsync(reservation);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Reservation created: {CustomerName} ({DateTime})", reservation.CustomerName, reservation.ReservationDateTime);

        var created = await _unitOfWork.Reservations.GetByIdWithDetailsAsync(reservation.Id);
        return _mapper.Map<ReservationDto>(created);
    }

    public async Task<ReservationDto> UpdateAsync(int id, CreateReservationDto dto)
    {
        var reservation = await _unitOfWork.Reservations.GetByIdAsync(id);
        if (reservation == null)
        {
            throw new KeyNotFoundException($"Reservation with ID {id} not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        ValidateStatus(dto.Status);

        if (dto.TableId.HasValue)
        {
            var table = await _unitOfWork.Tables.GetByIdAsync(dto.TableId.Value);
            if (table == null)
            {
                throw new InvalidOperationException("Selected table was not found");
            }
            if (table.BranchId != dto.BranchId)
            {
                throw new InvalidOperationException("Selected table does not belong to the selected branch");
            }
        }

        reservation.CustomerName        = dto.CustomerName;
        reservation.Phone               = dto.Phone;
        reservation.ReservationDateTime = dto.ReservationDateTime;
        reservation.Guests              = dto.Guests;
        reservation.Notes               = dto.Notes;
        reservation.Status              = dto.Status;
        reservation.TableId             = dto.TableId;
        reservation.BranchId            = dto.BranchId;
        reservation.UpdatedAt           = DateTime.UtcNow;

        await _unitOfWork.Reservations.UpdateAsync(reservation);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Reservation updated: {Id}", id);

        var updated = await _unitOfWork.Reservations.GetByIdWithDetailsAsync(id);
        return _mapper.Map<ReservationDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var reservation = await _unitOfWork.Reservations.GetByIdAsync(id);
        if (reservation == null) return false;

        reservation.IsDeleted = true;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Reservations.UpdateAsync(reservation);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Reservation deleted: {Id}", id);

        return true;
    }

    public async Task<ReservationDto> UpdateStatusAsync(int id, UpdateReservationStatusDto dto)
    {
        ValidateStatus(dto.Status);

        var reservation = await _unitOfWork.Reservations.GetByIdAsync(id);
        if (reservation == null)
        {
            throw new KeyNotFoundException($"Reservation with ID {id} not found");
        }

        reservation.Status    = dto.Status;
        reservation.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Reservations.UpdateAsync(reservation);

        if (dto.Status == ReservationStatus.ARRIVED.ToString() && reservation.TableId.HasValue)
        {
            var table = await _unitOfWork.Tables.GetByIdAsync(reservation.TableId.Value);
            if (table != null)
            {
                table.Status    = TableStatus.OCCUPIED.ToString();
                table.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Tables.UpdateAsync(table);
            }
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Reservation {Id} status changed to {Status}", id, dto.Status);

        var updated = await _unitOfWork.Reservations.GetByIdWithDetailsAsync(id);
        return _mapper.Map<ReservationDto>(updated);
    }

    private static void ValidateStatus(string status)
    {
        if (!ValidStatuses.Contains(status))
        {
            throw new InvalidOperationException($"Status must be one of: {string.Join(", ", ValidStatuses)}");
        }
    }
}
