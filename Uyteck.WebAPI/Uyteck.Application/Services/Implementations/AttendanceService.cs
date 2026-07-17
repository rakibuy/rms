using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Attendance;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class AttendanceService : IAttendanceService
{
    // Grace period before a check-in after the shift's scheduled start counts as LATE.
    private static readonly TimeSpan LateGracePeriod = TimeSpan.FromMinutes(15);

    // Hours per day beyond which worked time counts as overtime.
    private const decimal StandardWorkDayHours = 8m;

    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<AttendanceService> _logger;

    public AttendanceService(
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<AttendanceService> logger)
    {
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<AttendanceDto> CheckInAsync(int employeeProfileId)
    {
        var db = _dbContextAccessor.GetDbContext();

        var employee = await db.Set<EmployeeProfile>()
            .FirstOrDefaultAsync(e => e.Id == employeeProfileId && e.IsDeleted == false);
        if (employee == null)
        {
            throw new InvalidOperationException("Employee profile was not found");
        }

        var now = DateTime.UtcNow;
        var today = now.Date;

        var attendance = await db.Set<Attendance>()
            .FirstOrDefaultAsync(a => a.EmployeeProfileId == employeeProfileId && a.Date == today);

        if (attendance != null && attendance.CheckInTime.HasValue)
        {
            throw new InvalidOperationException("Employee has already checked in today");
        }

        // LATE detection: today's shift assignment (if any), start time + grace period.
        var status = AttendanceStatus.PRESENT.ToString();
        var todaysAssignment = await db.Set<ShiftAssignment>()
            .Include(a => a.Shift)
            .FirstOrDefaultAsync(a => a.EmployeeProfileId == employeeProfileId && a.Date == today);

        if (todaysAssignment != null)
        {
            var scheduledStart = today.Add(todaysAssignment.Shift.StartTime).Add(LateGracePeriod);
            if (now > scheduledStart)
            {
                status = AttendanceStatus.LATE.ToString();
            }
        }

        if (attendance == null)
        {
            attendance = new Attendance
            {
                EmployeeProfileId = employeeProfileId,
                Date              = today,
                CheckInTime       = now,
                Status            = status,
                OvertimeHours     = 0,
                CreatedAt         = DateTime.UtcNow,
                UpdatedAt         = DateTime.UtcNow
            };
            db.Set<Attendance>().Add(attendance);
        }
        else
        {
            attendance.CheckInTime = now;
            attendance.Status      = status;
            attendance.UpdatedAt   = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();

        _logger.LogInformation("Employee {EmployeeProfileId} checked in at {Time} (status {Status})", employeeProfileId, now, status);

        return _mapper.Map<AttendanceDto>(await LoadWithEmployeeAsync(db, attendance.Id));
    }

    public async Task<AttendanceDto> CheckOutAsync(int employeeProfileId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var today = DateTime.UtcNow.Date;

        var attendance = await db.Set<Attendance>()
            .FirstOrDefaultAsync(a => a.EmployeeProfileId == employeeProfileId && a.Date == today);

        if (attendance == null || !attendance.CheckInTime.HasValue)
        {
            throw new InvalidOperationException("Employee has not checked in today");
        }

        if (attendance.CheckOutTime.HasValue)
        {
            throw new InvalidOperationException("Employee has already checked out today");
        }

        var now = DateTime.UtcNow;
        attendance.CheckOutTime = now;

        var workedHours = (decimal)(now - attendance.CheckInTime.Value).TotalHours;
        workedHours = Math.Round(Math.Max(0, workedHours), 2);

        attendance.WorkedHours   = workedHours;
        attendance.OvertimeHours = Math.Round(Math.Max(0, workedHours - StandardWorkDayHours), 2);
        attendance.UpdatedAt     = DateTime.UtcNow;

        await db.SaveChangesAsync();

        _logger.LogInformation(
            "Employee {EmployeeProfileId} checked out at {Time} — worked {Worked}h, overtime {Overtime}h",
            employeeProfileId, now, attendance.WorkedHours, attendance.OvertimeHours);

        return _mapper.Map<AttendanceDto>(await LoadWithEmployeeAsync(db, attendance.Id));
    }

    public async Task<List<AttendanceDto>> GetByEmployeeAsync(int employeeProfileId, DateTime? startDate, DateTime? endDate)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query = db.Set<Attendance>()
            .Include(a => a.EmployeeProfile).ThenInclude(e => e.User)
            .Where(a => a.EmployeeProfileId == employeeProfileId)
            .AsQueryable();

        if (startDate.HasValue) query = query.Where(a => a.Date >= startDate.Value.Date);
        if (endDate.HasValue) query = query.Where(a => a.Date <= endDate.Value.Date);

        var items = await query.OrderByDescending(a => a.Date).ToListAsync();
        return _mapper.Map<List<AttendanceDto>>(items);
    }

    public async Task<PagedResult<AttendanceDto>> GetPagedAsync(AttendanceFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query = db.Set<Attendance>()
            .Include(a => a.EmployeeProfile).ThenInclude(e => e.User)
            .AsQueryable();

        if (filter.EmployeeProfileId.HasValue)
        {
            query = query.Where(a => a.EmployeeProfileId == filter.EmployeeProfileId.Value);
        }

        if (filter.BranchId.HasValue)
        {
            query = query.Where(a => a.EmployeeProfile.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(a => a.Date >= filter.StartDate.Value.Date);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(a => a.Date <= filter.EndDate.Value.Date);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(a => a.Status == filter.Status);
        }

        query = !string.IsNullOrWhiteSpace(filter.SortField)
            ? query.ApplyDynamicSort(filter.SortField, filter.SortOrder < 0)
            : query.OrderByDescending(a => a.Date);

        var paged = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<AttendanceDto>
        {
            Items = _mapper.Map<List<AttendanceDto>>(paged.Items),
            TotalCount = paged.TotalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<AttendanceDto> MarkManualAsync(ManualAttendanceDto dto)
    {
        var db = _dbContextAccessor.GetDbContext();

        var employee = await db.Set<EmployeeProfile>()
            .FirstOrDefaultAsync(e => e.Id == dto.EmployeeProfileId && e.IsDeleted == false);
        if (employee == null)
        {
            throw new InvalidOperationException("Employee profile was not found");
        }

        var dateOnly = dto.Date.Date;
        var attendance = await db.Set<Attendance>()
            .FirstOrDefaultAsync(a => a.EmployeeProfileId == dto.EmployeeProfileId && a.Date == dateOnly);

        if (attendance == null)
        {
            attendance = new Attendance
            {
                EmployeeProfileId = dto.EmployeeProfileId,
                Date              = dateOnly,
                CreatedAt         = DateTime.UtcNow
            };
            db.Set<Attendance>().Add(attendance);
        }

        attendance.Status       = dto.Status;
        attendance.CheckInTime  = dto.CheckInTime;
        attendance.CheckOutTime = dto.CheckOutTime;
        attendance.Notes        = dto.Notes;

        if (dto.CheckInTime.HasValue && dto.CheckOutTime.HasValue)
        {
            var workedHours = Math.Round(Math.Max(0, (decimal)(dto.CheckOutTime.Value - dto.CheckInTime.Value).TotalHours), 2);
            attendance.WorkedHours   = workedHours;
            attendance.OvertimeHours = Math.Round(Math.Max(0, workedHours - StandardWorkDayHours), 2);
        }

        attendance.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Attendance manually set for employee {EmployeeProfileId} on {Date}: {Status}", dto.EmployeeProfileId, dateOnly, dto.Status);

        return _mapper.Map<AttendanceDto>(await LoadWithEmployeeAsync(db, attendance.Id));
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private static Task<Attendance> LoadWithEmployeeAsync(Microsoft.EntityFrameworkCore.DbContext db, int id) =>
        db.Set<Attendance>().Include(a => a.EmployeeProfile).ThenInclude(e => e.User).FirstAsync(a => a.Id == id);
}
