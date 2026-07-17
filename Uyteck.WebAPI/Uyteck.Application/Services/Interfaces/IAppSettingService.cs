using Uyteck.Application.DTOs.AppSetting;
using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IAppSettingService
{
    Task<PagedResult<AppSettingDto>> GetPagedAsync(AppSettingFilterDto filter);
    Task<List<string>>               GetCategoriesAsync();
    Task<AppSettingDto?>             GetByIdAsync(int id);
    Task<AppSettingDto>              UpsertAsync(UpsertAppSettingDto dto, int updatedBy);
    Task<bool>                       DeleteAsync(int id);
}
