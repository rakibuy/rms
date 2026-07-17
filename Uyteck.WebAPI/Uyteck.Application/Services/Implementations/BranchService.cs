using AutoMapper;
using Uyteck.Application.DTOs.Branch;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class BranchService : IBranchService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<BranchService> _logger;

    public BranchService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<BranchService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<BranchDto?> GetByIdAsync(int id)
    {
        var branch = await _unitOfWork.Branches.GetByIdWithManagerAsync(id);
        return branch == null ? null : _mapper.Map<BranchDto>(branch);
    }

    public async Task<PagedResult<BranchDto>> GetPagedAsync(BranchFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Branches.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<BranchDto>
        {
            Items = _mapper.Map<List<BranchDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<BranchDto>> GetAllWithoutPaginationAsync()
    {
        var branches = await _unitOfWork.Branches.GetAllAsync();
        var active = branches.Where(b => b.IsDeleted == false).OrderBy(b => b.Name).ToList();
        return _mapper.Map<List<BranchDto>>(active);
    }

    public async Task<BranchDto> CreateAsync(CreateBranchDto dto)
    {
        var existingName = await _unitOfWork.Branches.GetByNameAsync(dto.Name);
        if (existingName != null)
        {
            throw new InvalidOperationException("Branch with this name already exists");
        }

        var existingCode = await _unitOfWork.Branches.GetByCodeAsync(dto.Code);
        if (existingCode != null)
        {
            throw new InvalidOperationException("Branch with this code already exists");
        }

        if (dto.ManagerUserId.HasValue)
        {
            var manager = await _unitOfWork.Users.GetByIdAsync(dto.ManagerUserId.Value);
            if (manager == null)
            {
                throw new InvalidOperationException("Selected manager user was not found");
            }
        }

        var branch = _mapper.Map<Branch>(dto);
        branch.CreatedAt = DateTime.UtcNow;
        branch.UpdatedAt = DateTime.UtcNow;
        branch.IsDeleted = false;

        await _unitOfWork.Branches.AddAsync(branch);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Branch created: {BranchName} ({BranchCode})", branch.Name, branch.Code);

        var created = await _unitOfWork.Branches.GetByIdWithManagerAsync(branch.Id);
        return _mapper.Map<BranchDto>(created);
    }

    public async Task<BranchDto> UpdateAsync(int id, CreateBranchDto dto)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(id);
        if (branch == null)
        {
            throw new KeyNotFoundException($"Branch with ID {id} not found");
        }

        var existingName = await _unitOfWork.Branches.GetByNameAsync(dto.Name);
        if (existingName != null && existingName.Id != id)
        {
            throw new InvalidOperationException("Branch with this name already exists");
        }

        var existingCode = await _unitOfWork.Branches.GetByCodeAsync(dto.Code);
        if (existingCode != null && existingCode.Id != id)
        {
            throw new InvalidOperationException("Branch with this code already exists");
        }

        if (dto.ManagerUserId.HasValue)
        {
            var manager = await _unitOfWork.Users.GetByIdAsync(dto.ManagerUserId.Value);
            if (manager == null)
            {
                throw new InvalidOperationException("Selected manager user was not found");
            }
        }

        branch.Name          = dto.Name;
        branch.Code          = dto.Code;
        branch.Address       = dto.Address;
        branch.Phone         = dto.Phone;
        branch.Email         = dto.Email;
        branch.ManagerUserId = dto.ManagerUserId;
        branch.IsActive      = dto.IsActive;
        branch.UpdatedAt     = DateTime.UtcNow;

        await _unitOfWork.Branches.UpdateAsync(branch);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Branch updated: {BranchId}", id);

        var updated = await _unitOfWork.Branches.GetByIdWithManagerAsync(id);
        return _mapper.Map<BranchDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(id);
        if (branch == null) return false;

        branch.IsDeleted = true;
        branch.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Branches.UpdateAsync(branch);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Branch deleted: {BranchId}", id);

        return true;
    }
}
