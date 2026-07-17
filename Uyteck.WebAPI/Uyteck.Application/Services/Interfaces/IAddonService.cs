using Uyteck.Application.DTOs.Addon;
using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IAddonService
{
    Task<AddonDto?> GetByIdAsync(int id);
    Task<PagedResult<AddonDto>> GetPagedAsync(AddonFilterDto filter);
    Task<List<AddonDto>> GetAllWithoutPaginationAsync();
    Task<AddonDto> CreateAsync(CreateAddonDto dto);
    Task<AddonDto> UpdateAsync(int id, CreateAddonDto dto);
    Task<bool> DeleteAsync(int id);
}
