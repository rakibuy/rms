using Uyteck.Application.DTOs.Shift;

namespace Uyteck.Application.Services.Interfaces;

public interface IShiftService
{
    // Shift lookup CRUD (small list, no pagination)
    Task<ShiftDto?> GetByIdAsync(int id);
    Task<List<ShiftDto>> GetAllAsync();
    Task<ShiftDto> CreateAsync(CreateShiftDto dto);
    Task<ShiftDto> UpdateAsync(int id, CreateShiftDto dto);
    Task<bool> DeleteAsync(int id);

    // Shift assignments
    Task<ShiftAssignmentDto> AssignAsync(CreateShiftAssignmentDto dto);
    Task<List<ShiftAssignmentDto>> GetAssignmentsAsync(ShiftAssignmentFilterDto filter);
    Task<bool> RemoveAssignmentAsync(int id);
}
