using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.AppSetting;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class AppSettingService : IAppSettingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AppSettingService> _logger;

    public AppSettingService(IUnitOfWork unitOfWork, ILogger<AppSettingService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger     = logger;
    }

    public async Task<PagedResult<AppSettingDto>> GetPagedAsync(AppSettingFilterDto filter)
    {
        var query = _unitOfWork.Repository<AppSetting>().Query()
                               .Where(s => !s.IsDeleted);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.ToLower();
            query = query.Where(x =>
                x.SettingKey.ToLower().Contains(s) ||
                (x.Description != null && x.Description.ToLower().Contains(s)) ||
                (x.Category    != null && x.Category.ToLower().Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
            query = query.Where(x => x.Category == filter.Category);

        query = query.OrderBy(x => x.Category).ThenBy(x => x.SettingKey);

        var paged = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<AppSettingDto>
        {
            Items      = paged.Items.Select(Map).ToList(),
            TotalCount = paged.TotalCount,
            PageNumber = paged.PageNumber,
            PageSize   = paged.PageSize
        };
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        return await _unitOfWork.Repository<AppSetting>().Query()
            .Where(s => !s.IsDeleted && s.Category != null)
            .Select(s => s.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<AppSettingDto?> GetByIdAsync(int id)
    {
        var entity = await _unitOfWork.Repository<AppSetting>().GetByIdAsync(id);
        return entity == null || entity.IsDeleted ? null : Map(entity);
    }

    public async Task<AppSettingDto> UpsertAsync(UpsertAppSettingDto dto, int updatedBy)
    {
        // Check for existing by key
        var existing = await _unitOfWork.Repository<AppSetting>().Query()
            .FirstOrDefaultAsync(s => s.SettingKey == dto.SettingKey && !s.IsDeleted);

        if (existing != null)
        {
            if (existing.IsReadonly)
                throw new InvalidOperationException($"Setting '{dto.SettingKey}' is read-only.");

            existing.SettingValue = dto.SettingValue;
            existing.Description  = dto.Description;
            existing.Category     = dto.Category;
            existing.IsEncrypted  = dto.IsEncrypted;
            existing.IsReadonly   = dto.IsReadonly;
            existing.UpdatedAt    = DateTime.UtcNow;
            existing.UpdatedBy    = updatedBy;

            await _unitOfWork.Repository<AppSetting>().UpdateAsync(existing);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("AppSetting updated: {Key}", dto.SettingKey);
            return Map(existing);
        }
        else
        {
            var entity = new AppSetting
            {
                SettingKey   = dto.SettingKey,
                SettingValue = dto.SettingValue,
                Description  = dto.Description,
                Category     = dto.Category,
                IsEncrypted  = dto.IsEncrypted,
                IsReadonly   = dto.IsReadonly,
                IsDeleted    = false,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow,
                UpdatedBy    = updatedBy
            };
            await _unitOfWork.Repository<AppSetting>().AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("AppSetting created: {Key}", dto.SettingKey);
            return Map(entity);
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _unitOfWork.Repository<AppSetting>().GetByIdAsync(id);
        if (entity == null || entity.IsDeleted) return false;

        if (entity.IsReadonly)
            throw new InvalidOperationException("Cannot delete a read-only setting.");

        entity.IsDeleted  = true;
        entity.UpdatedAt  = DateTime.UtcNow;
        await _unitOfWork.Repository<AppSetting>().UpdateAsync(entity);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    private static AppSettingDto Map(AppSetting s) => new()
    {
        Id           = s.Id,
        SettingKey   = s.SettingKey,
        SettingValue = s.SettingValue,
        Description  = s.Description,
        Category     = s.Category,
        IsEncrypted  = s.IsEncrypted,
        IsReadonly   = s.IsReadonly,
        CreatedAt    = s.CreatedAt,
        UpdatedAt    = s.UpdatedAt,
        UpdatedBy    = s.UpdatedBy
    };
}
