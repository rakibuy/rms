using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Table;

namespace Uyteck.Application.Services.Interfaces;

public interface ITableService
{
    Task<TableDto?> GetByIdAsync(int id);
    Task<PagedResult<TableDto>> GetPagedAsync(TableFilterDto filter);
    Task<List<TableDto>> GetAllWithoutPaginationAsync();
    Task<TableDto> CreateAsync(CreateTableDto dto);
    Task<TableDto> UpdateAsync(int id, CreateTableDto dto);
    Task<bool> DeleteAsync(int id);

    Task<TableDto> MergeAsync(int id, MergeTableDto dto);
    Task<TableDto> SplitAsync(int id);
    Task<TableDto> TransferAsync(int id, TransferTableDto dto);
}
