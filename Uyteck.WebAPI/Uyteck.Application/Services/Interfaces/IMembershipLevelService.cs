using Uyteck.Application.DTOs.MembershipLevel;

namespace Uyteck.Application.Services.Interfaces;

public interface IMembershipLevelService
{
    Task<MembershipLevelDto?> GetByIdAsync(int id);
    Task<List<MembershipLevelDto>> GetAllAsync();
    Task<MembershipLevelDto> CreateAsync(CreateMembershipLevelDto dto);
    Task<MembershipLevelDto> UpdateAsync(int id, CreateMembershipLevelDto dto);
    Task<bool> DeleteAsync(int id);
}
