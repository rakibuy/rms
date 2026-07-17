using Uyteck.Application.DTOs.Branch;
using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IBranchService
{
    Task<BranchDto?> GetByIdAsync(int id);
    Task<PagedResult<BranchDto>> GetPagedAsync(BranchFilterDto filter);
    Task<List<BranchDto>> GetAllWithoutPaginationAsync();
    Task<BranchDto> CreateAsync(CreateBranchDto dto);
    Task<BranchDto> UpdateAsync(int id, CreateBranchDto dto);
    Task<bool> DeleteAsync(int id);
}
