using AutoMapper;
using Uyteck.Application.DTOs.Addon;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class AddonService : IAddonService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<AddonService> _logger;

    public AddonService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<AddonService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<AddonDto?> GetByIdAsync(int id)
    {
        var addon = await _unitOfWork.Addons.GetByIdAsync(id);
        return addon == null ? null : _mapper.Map<AddonDto>(addon);
    }

    public async Task<PagedResult<AddonDto>> GetPagedAsync(AddonFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Addons.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<AddonDto>
        {
            Items = _mapper.Map<List<AddonDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<AddonDto>> GetAllWithoutPaginationAsync()
    {
        var addons = await _unitOfWork.Addons.GetAllAsync();
        var active = addons.Where(a => a.IsDeleted == false).OrderBy(a => a.Name).ToList();
        return _mapper.Map<List<AddonDto>>(active);
    }

    public async Task<AddonDto> CreateAsync(CreateAddonDto dto)
    {
        var existing = await _unitOfWork.Addons.GetByNameAsync(dto.Name);
        if (existing != null)
        {
            throw new InvalidOperationException("An addon with this name already exists");
        }

        var addon = _mapper.Map<Addon>(dto);
        addon.CreatedAt = DateTime.UtcNow;
        addon.UpdatedAt = DateTime.UtcNow;
        addon.IsDeleted = false;

        await _unitOfWork.Addons.AddAsync(addon);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Addon created: {Name}", addon.Name);

        return _mapper.Map<AddonDto>(addon);
    }

    public async Task<AddonDto> UpdateAsync(int id, CreateAddonDto dto)
    {
        var addon = await _unitOfWork.Addons.GetByIdAsync(id);
        if (addon == null)
        {
            throw new KeyNotFoundException($"Addon with ID {id} not found");
        }

        var existing = await _unitOfWork.Addons.GetByNameAsync(dto.Name);
        if (existing != null && existing.Id != id)
        {
            throw new InvalidOperationException("An addon with this name already exists");
        }

        addon.Name       = dto.Name;
        addon.ExtraPrice = dto.ExtraPrice;
        addon.IsActive   = dto.IsActive;
        addon.UpdatedAt  = DateTime.UtcNow;

        await _unitOfWork.Addons.UpdateAsync(addon);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Addon updated: {Id}", id);

        return _mapper.Map<AddonDto>(addon);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var addon = await _unitOfWork.Addons.GetByIdAsync(id);
        if (addon == null) return false;

        addon.IsDeleted = true;
        addon.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Addons.UpdateAsync(addon);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Addon deleted: {Id}", id);

        return true;
    }
}
