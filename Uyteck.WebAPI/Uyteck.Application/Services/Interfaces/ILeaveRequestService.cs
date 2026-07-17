using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.LeaveRequest;

namespace Uyteck.Application.Services.Interfaces;

public interface ILeaveRequestService
{
    Task<LeaveRequestDto?> GetByIdAsync(int id);
    Task<PagedResult<LeaveRequestDto>> GetPagedAsync(LeaveRequestFilterDto filter);
    Task<LeaveRequestDto> CreateAsync(CreateLeaveRequestDto dto);
    Task<LeaveRequestDto> ApproveAsync(int id, int approverUserId);
    Task<LeaveRequestDto> RejectAsync(int id, int approverUserId);
    Task<bool> CancelAsync(int id);
}
