using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.EmployeeProfile;

namespace Uyteck.Application.Services.Interfaces;

public interface IEmployeeProfileService
{
    Task<EmployeeProfileDto?> GetByIdAsync(int id);
    Task<PagedResult<EmployeeProfileDto>> GetPagedAsync(EmployeeProfileFilterDto filter);
    Task<EmployeeProfileDto> CreateAsync(CreateEmployeeProfileDto dto);
    Task<EmployeeProfileDto> UpdateAsync(int id, UpdateEmployeeProfileDto dto);
    Task<bool> DeleteAsync(int id);
}
