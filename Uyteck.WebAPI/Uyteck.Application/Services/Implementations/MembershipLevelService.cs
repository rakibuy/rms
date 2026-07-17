using AutoMapper;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.MembershipLevel;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class MembershipLevelService : IMembershipLevelService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<MembershipLevelService> _logger;

    public MembershipLevelService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<MembershipLevelService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<MembershipLevelDto?> GetByIdAsync(int id)
    {
        var level = await _unitOfWork.MembershipLevels.GetByIdAsync(id);
        return level == null ? null : _mapper.Map<MembershipLevelDto>(level);
    }

    public async Task<List<MembershipLevelDto>> GetAllAsync()
    {
        var levels = await _unitOfWork.MembershipLevels.GetAllOrderedAsync();
        return _mapper.Map<List<MembershipLevelDto>>(levels);
    }

    public async Task<MembershipLevelDto> CreateAsync(CreateMembershipLevelDto dto)
    {
        var existing = await _unitOfWork.MembershipLevels.GetByNameAsync(dto.Name);
        if (existing != null)
        {
            throw new InvalidOperationException("A membership level with this name already exists");
        }

        var level = _mapper.Map<MembershipLevel>(dto);
        level.CreatedAt = DateTime.UtcNow;
        level.UpdatedAt = DateTime.UtcNow;
        level.IsDeleted = false;

        await _unitOfWork.MembershipLevels.AddAsync(level);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Membership level created: {Name}", level.Name);

        return _mapper.Map<MembershipLevelDto>(level);
    }

    public async Task<MembershipLevelDto> UpdateAsync(int id, CreateMembershipLevelDto dto)
    {
        var level = await _unitOfWork.MembershipLevels.GetByIdAsync(id);
        if (level == null)
        {
            throw new KeyNotFoundException($"Membership level with ID {id} not found");
        }

        var existing = await _unitOfWork.MembershipLevels.GetByNameAsync(dto.Name);
        if (existing != null && existing.Id != id)
        {
            throw new InvalidOperationException("A membership level with this name already exists");
        }

        level.Name              = dto.Name;
        level.MinPointsRequired = dto.MinPointsRequired;
        level.DiscountPercent   = dto.DiscountPercent;
        level.IsActive          = dto.IsActive;
        level.DisplayOrder      = dto.DisplayOrder;
        level.UpdatedAt         = DateTime.UtcNow;

        await _unitOfWork.MembershipLevels.UpdateAsync(level);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Membership level updated: {Id}", id);

        return _mapper.Map<MembershipLevelDto>(level);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var level = await _unitOfWork.MembershipLevels.GetByIdAsync(id);
        if (level == null) return false;

        level.IsDeleted = true;
        level.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.MembershipLevels.UpdateAsync(level);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Membership level deleted: {Id}", id);

        return true;
    }
}
