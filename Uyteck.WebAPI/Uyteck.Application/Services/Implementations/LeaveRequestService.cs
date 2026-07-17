using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.LeaveRequest;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class LeaveRequestService : ILeaveRequestService
{
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<LeaveRequestService> _logger;

    public LeaveRequestService(
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<LeaveRequestService> logger)
    {
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<LeaveRequestDto?> GetByIdAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var request = await DetailsQuery(db).FirstOrDefaultAsync(l => l.Id == id);
        return request == null ? null : _mapper.Map<LeaveRequestDto>(request);
    }

    public async Task<PagedResult<LeaveRequestDto>> GetPagedAsync(LeaveRequestFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();
        var query = DetailsQuery(db).AsQueryable();

        if (filter.EmployeeProfileId.HasValue)
        {
            query = query.Where(l => l.EmployeeProfileId == filter.EmployeeProfileId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(l => l.Status == filter.Status);
        }

        query = !string.IsNullOrWhiteSpace(filter.SortField)
            ? query.ApplyDynamicSort(filter.SortField, filter.SortOrder < 0)
            : query.OrderByDescending(l => l.CreatedAt);

        var paged = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<LeaveRequestDto>
        {
            Items = _mapper.Map<List<LeaveRequestDto>>(paged.Items),
            TotalCount = paged.TotalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<LeaveRequestDto> CreateAsync(CreateLeaveRequestDto dto)
    {
        if (dto.EndDate.Date < dto.StartDate.Date)
        {
            throw new InvalidOperationException("End date cannot be before start date");
        }

        var db = _dbContextAccessor.GetDbContext();

        var employee = await db.Set<EmployeeProfile>()
            .FirstOrDefaultAsync(e => e.Id == dto.EmployeeProfileId && e.IsDeleted == false);
        if (employee == null)
        {
            throw new InvalidOperationException("Employee profile was not found");
        }

        var request = new Core.Entities.LeaveRequest
        {
            EmployeeProfileId = dto.EmployeeProfileId,
            LeaveType         = dto.LeaveType,
            StartDate         = dto.StartDate.Date,
            EndDate           = dto.EndDate.Date,
            Reason            = dto.Reason,
            Status            = LeaveStatus.PENDING.ToString(),
            CreatedAt         = DateTime.UtcNow,
            UpdatedAt         = DateTime.UtcNow
        };

        db.Set<Core.Entities.LeaveRequest>().Add(request);
        await db.SaveChangesAsync();

        _logger.LogInformation("Leave request created for employee {EmployeeProfileId}", dto.EmployeeProfileId);

        return await LoadDtoAsync(db, request.Id);
    }

    public async Task<LeaveRequestDto> ApproveAsync(int id, int approverUserId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var request = await GetRequiredAsync(db, id);

        if (request.Status != LeaveStatus.PENDING.ToString())
        {
            throw new InvalidOperationException("Only pending leave requests can be approved");
        }

        request.Status           = LeaveStatus.APPROVED.ToString();
        request.ApprovedByUserId = approverUserId;
        request.ApprovedAt       = DateTime.UtcNow;
        request.UpdatedAt        = DateTime.UtcNow;

        // Nice-to-have: backfill Attendance rows with ON_LEAVE for any day in [StartDate, EndDate]
        // that is today or in the past. Kept intentionally simple — it does not touch future dates
        // (those get ON_LEAVE naturally via check-in/absence handling once the day arrives) and it
        // never overwrites a day that already has a check-in/check-out recorded.
        var today = DateTime.UtcNow.Date;
        var backfillEnd = request.EndDate.Date < today ? request.EndDate.Date : today;

        for (var date = request.StartDate.Date; date <= backfillEnd; date = date.AddDays(1))
        {
            var attendance = await db.Set<Attendance>()
                .FirstOrDefaultAsync(a => a.EmployeeProfileId == request.EmployeeProfileId && a.Date == date);

            if (attendance == null)
            {
                db.Set<Attendance>().Add(new Attendance
                {
                    EmployeeProfileId = request.EmployeeProfileId,
                    Date              = date,
                    Status            = AttendanceStatus.ON_LEAVE.ToString(),
                    OvertimeHours     = 0,
                    CreatedAt         = DateTime.UtcNow,
                    UpdatedAt         = DateTime.UtcNow
                });
            }
            else if (!attendance.CheckInTime.HasValue)
            {
                attendance.Status    = AttendanceStatus.ON_LEAVE.ToString();
                attendance.UpdatedAt = DateTime.UtcNow;
            }
        }

        await db.SaveChangesAsync();

        _logger.LogInformation("Leave request {Id} approved by user {ApproverUserId}", id, approverUserId);

        return await LoadDtoAsync(db, id);
    }

    public async Task<LeaveRequestDto> RejectAsync(int id, int approverUserId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var request = await GetRequiredAsync(db, id);

        if (request.Status != LeaveStatus.PENDING.ToString())
        {
            throw new InvalidOperationException("Only pending leave requests can be rejected");
        }

        request.Status           = LeaveStatus.REJECTED.ToString();
        request.ApprovedByUserId = approverUserId;
        request.ApprovedAt       = DateTime.UtcNow;
        request.UpdatedAt        = DateTime.UtcNow;

        await db.SaveChangesAsync();

        _logger.LogInformation("Leave request {Id} rejected by user {ApproverUserId}", id, approverUserId);

        return await LoadDtoAsync(db, id);
    }

    public async Task<bool> CancelAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var request = await GetRequiredAsync(db, id);

        if (request.Status is not (nameof(LeaveStatus.PENDING) or nameof(LeaveStatus.APPROVED)))
        {
            throw new InvalidOperationException("Only pending or approved leave requests can be cancelled");
        }

        request.Status    = LeaveStatus.CANCELLED.ToString();
        request.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Leave request {Id} cancelled", id);
        return true;
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private static IQueryable<Core.Entities.LeaveRequest> DetailsQuery(Microsoft.EntityFrameworkCore.DbContext db) =>
        db.Set<Core.Entities.LeaveRequest>()
            .Include(l => l.EmployeeProfile).ThenInclude(e => e.User)
            .Include(l => l.ApprovedByUser);

    private static async Task<Core.Entities.LeaveRequest> GetRequiredAsync(Microsoft.EntityFrameworkCore.DbContext db, int id)
    {
        var request = await db.Set<Core.Entities.LeaveRequest>().FirstOrDefaultAsync(l => l.Id == id);
        if (request == null)
        {
            throw new KeyNotFoundException($"Leave request with ID {id} not found");
        }
        return request;
    }

    private async Task<LeaveRequestDto> LoadDtoAsync(Microsoft.EntityFrameworkCore.DbContext db, int id)
    {
        var reloaded = await DetailsQuery(db).FirstAsync(l => l.Id == id);
        return _mapper.Map<LeaveRequestDto>(reloaded);
    }
}
