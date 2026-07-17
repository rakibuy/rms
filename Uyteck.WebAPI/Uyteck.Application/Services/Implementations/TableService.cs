using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Table;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class TableService : ITableService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<TableService> _logger;

    private static readonly string[] ValidStatuses = Enum.GetNames(typeof(TableStatus));

    public TableService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<TableService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<TableDto?> GetByIdAsync(int id)
    {
        var table = await _unitOfWork.Tables.GetByIdWithDetailsAsync(id);
        return table == null ? null : _mapper.Map<TableDto>(table);
    }

    public async Task<PagedResult<TableDto>> GetPagedAsync(TableFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Tables.GetPagedAsync(
            filter.Search, filter.BranchId, filter.Status,
            filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<TableDto>
        {
            Items = _mapper.Map<List<TableDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<TableDto>> GetAllWithoutPaginationAsync()
    {
        var (items, _) = await _unitOfWork.Tables.GetPagedAsync(
            null, null, null, "TableNumber", 1, 1, 1000);
        return _mapper.Map<List<TableDto>>(items);
    }

    public async Task<TableDto> CreateAsync(CreateTableDto dto)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        ValidateStatus(dto.Status);

        var existing = await _unitOfWork.Tables.GetByNumberAsync(dto.TableNumber, dto.BranchId);
        if (existing != null)
        {
            throw new InvalidOperationException("A table with this number already exists in the selected branch");
        }

        var table = _mapper.Map<RestaurantTable>(dto);
        table.CreatedAt = DateTime.UtcNow;
        table.UpdatedAt = DateTime.UtcNow;
        table.IsDeleted = false;

        await _unitOfWork.Tables.AddAsync(table);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Table created: {TableNumber} (branch {BranchId})", table.TableNumber, table.BranchId);

        var created = await _unitOfWork.Tables.GetByIdWithDetailsAsync(table.Id);
        return _mapper.Map<TableDto>(created);
    }

    public async Task<TableDto> UpdateAsync(int id, CreateTableDto dto)
    {
        var table = await _unitOfWork.Tables.GetByIdAsync(id);
        if (table == null)
        {
            throw new KeyNotFoundException($"Table with ID {id} not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        ValidateStatus(dto.Status);

        var existing = await _unitOfWork.Tables.GetByNumberAsync(dto.TableNumber, dto.BranchId);
        if (existing != null && existing.Id != id)
        {
            throw new InvalidOperationException("A table with this number already exists in the selected branch");
        }

        table.TableNumber = dto.TableNumber;
        table.Capacity    = dto.Capacity;
        table.Floor       = dto.Floor;
        table.Area        = dto.Area;
        table.Status      = dto.Status;
        table.BranchId    = dto.BranchId;
        table.IsActive    = dto.IsActive;
        table.UpdatedAt   = DateTime.UtcNow;

        await _unitOfWork.Tables.UpdateAsync(table);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Table updated: {TableId}", id);

        var updated = await _unitOfWork.Tables.GetByIdWithDetailsAsync(id);
        return _mapper.Map<TableDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var table = await _unitOfWork.Tables.GetByIdAsync(id);
        if (table == null) return false;

        table.IsDeleted = true;
        table.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tables.UpdateAsync(table);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Table deleted: {TableId}", id);

        return true;
    }

    public async Task<TableDto> MergeAsync(int id, MergeTableDto dto)
    {
        if (id == dto.TargetTableId)
        {
            throw new InvalidOperationException("A table cannot be merged into itself");
        }

        var source = await _unitOfWork.Tables.GetByIdAsync(id);
        if (source == null)
        {
            throw new KeyNotFoundException($"Table with ID {id} not found");
        }

        var target = await _unitOfWork.Tables.GetByIdAsync(dto.TargetTableId);
        if (target == null)
        {
            throw new InvalidOperationException("Target table was not found");
        }

        if (source.BranchId != target.BranchId)
        {
            throw new InvalidOperationException("Tables must belong to the same branch to be merged");
        }

        if (target.MergedIntoTableId.HasValue)
        {
            throw new InvalidOperationException("Target table is already merged into another table");
        }

        source.MergedIntoTableId = target.Id;
        source.Status = TableStatus.OCCUPIED.ToString();
        source.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tables.UpdateAsync(source);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Table {SourceId} merged into table {TargetId}", id, dto.TargetTableId);

        var updated = await _unitOfWork.Tables.GetByIdWithDetailsAsync(id);
        return _mapper.Map<TableDto>(updated);
    }

    public async Task<TableDto> SplitAsync(int id)
    {
        var table = await _unitOfWork.Tables.GetByIdAsync(id);
        if (table == null)
        {
            throw new KeyNotFoundException($"Table with ID {id} not found");
        }

        table.MergedIntoTableId = null;
        table.Status = TableStatus.AVAILABLE.ToString();
        table.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tables.UpdateAsync(table);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Table {TableId} split (unmerged)", id);

        var updated = await _unitOfWork.Tables.GetByIdWithDetailsAsync(id);
        return _mapper.Map<TableDto>(updated);
    }

    public async Task<TableDto> TransferAsync(int id, TransferTableDto dto)
    {
        if (id == dto.ToTableId)
        {
            throw new InvalidOperationException("Cannot transfer a table to itself");
        }

        var source = await _unitOfWork.Tables.GetByIdAsync(id);
        if (source == null)
        {
            throw new KeyNotFoundException($"Table with ID {id} not found");
        }

        var target = await _unitOfWork.Tables.GetByIdAsync(dto.ToTableId);
        if (target == null)
        {
            throw new InvalidOperationException("Target table was not found");
        }

        if (target.Status != TableStatus.AVAILABLE.ToString())
        {
            throw new InvalidOperationException("Target table must be Available to receive a transfer");
        }

        target.Status = source.Status;
        target.UpdatedAt = DateTime.UtcNow;

        source.Status = TableStatus.AVAILABLE.ToString();
        source.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tables.UpdateAsync(target);
        await _unitOfWork.Tables.UpdateAsync(source);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Table {SourceId} transferred to table {TargetId}", id, dto.ToTableId);

        var updated = await _unitOfWork.Tables.GetByIdWithDetailsAsync(id);
        return _mapper.Map<TableDto>(updated);
    }

    private static void ValidateStatus(string status)
    {
        if (!ValidStatuses.Contains(status))
        {
            throw new InvalidOperationException($"Status must be one of: {string.Join(", ", ValidStatuses)}");
        }
    }
}
