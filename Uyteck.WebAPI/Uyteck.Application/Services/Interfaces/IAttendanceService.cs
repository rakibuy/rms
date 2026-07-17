using Uyteck.Application.DTOs.Attendance;
using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IAttendanceService
{
    Task<AttendanceDto> CheckInAsync(int employeeProfileId);
    Task<AttendanceDto> CheckOutAsync(int employeeProfileId);

    Task<List<AttendanceDto>> GetByEmployeeAsync(int employeeProfileId, DateTime? startDate, DateTime? endDate);
    Task<PagedResult<AttendanceDto>> GetPagedAsync(AttendanceFilterDto filter);

    /// <summary>Admin manual correction / backfill (e.g. mark absent, fix times).</summary>
    Task<AttendanceDto> MarkManualAsync(ManualAttendanceDto dto);
}
