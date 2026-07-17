using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.IpRestriction;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>No dedicated repository — IpRestrictionRule is a simple config table, mirrors
/// PrinterService/PurchaseReturnService's use of the generic IUnitOfWork.Repository&lt;T&gt;() /
/// IDbContextAccessor pattern. The active-rule list is cached briefly (1 minute) in IMemoryCache since
/// IpRestrictionMiddleware calls GetActiveRulesAsync on every single request.</summary>
public class IpRestrictionRuleService : IIpRestrictionRuleService
{
    public const string ActiveRulesCacheKey = "ip_restriction_active_rules";

    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMemoryCache _cache;
    private readonly IMapper _mapper;
    private readonly ILogger<IpRestrictionRuleService> _logger;

    public IpRestrictionRuleService(
        IDbContextAccessor dbContextAccessor,
        IMemoryCache cache,
        IMapper mapper,
        ILogger<IpRestrictionRuleService> logger)
    {
        _dbContextAccessor = dbContextAccessor;
        _cache = cache;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IpRestrictionRuleDto?> GetByIdAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var entity = await db.Set<IpRestrictionRule>().FirstOrDefaultAsync(r => r.Id == id);
        return entity == null ? null : _mapper.Map<IpRestrictionRuleDto>(entity);
    }

    public async Task<PagedResult<IpRestrictionRuleDto>> GetPagedAsync(IpRestrictionRuleFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();
        var query = db.Set<IpRestrictionRule>().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.ToLower();
            query = query.Where(r => r.IpAddressOrCidr.ToLower().Contains(s)
                || (r.Description != null && r.Description.ToLower().Contains(s)));
        }

        if (filter.IsAllowed.HasValue)
        {
            query = query.Where(r => r.IsAllowed == filter.IsAllowed.Value);
        }

        query = !string.IsNullOrWhiteSpace(filter.SortField)
            ? query.ApplyDynamicSort(filter.SortField, filter.SortOrder < 0)
            : query.OrderByDescending(r => r.CreatedAt);

        var totalCount = await query.CountAsync();
        var items = await query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync();

        return new PagedResult<IpRestrictionRuleDto>
        {
            Items = _mapper.Map<List<IpRestrictionRuleDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<IpRestrictionRuleDto> CreateAsync(CreateIpRestrictionRuleDto dto)
    {
        ValidateNotLocalhost(dto.IpAddressOrCidr, dto.IsAllowed);

        var db = _dbContextAccessor.GetDbContext();
        var rule = new IpRestrictionRule
        {
            IpAddressOrCidr = dto.IpAddressOrCidr.Trim(),
            IsAllowed       = dto.IsAllowed,
            Description     = dto.Description,
            IsActive        = dto.IsActive,
            CreatedAt       = DateTime.UtcNow,
            UpdatedAt       = DateTime.UtcNow,
            IsDeleted       = false
        };

        db.Set<IpRestrictionRule>().Add(rule);
        await db.SaveChangesAsync();

        InvalidateCache();
        _logger.LogInformation("IP restriction rule created: {Ip} ({Type})", rule.IpAddressOrCidr, rule.IsAllowed ? "ALLOW" : "BLOCK");

        return _mapper.Map<IpRestrictionRuleDto>(rule);
    }

    public async Task<IpRestrictionRuleDto> UpdateAsync(int id, CreateIpRestrictionRuleDto dto)
    {
        ValidateNotLocalhost(dto.IpAddressOrCidr, dto.IsAllowed);

        var db = _dbContextAccessor.GetDbContext();
        var rule = await db.Set<IpRestrictionRule>().FirstOrDefaultAsync(r => r.Id == id);
        if (rule == null)
        {
            throw new KeyNotFoundException($"IP restriction rule with ID {id} not found");
        }

        rule.IpAddressOrCidr = dto.IpAddressOrCidr.Trim();
        rule.IsAllowed       = dto.IsAllowed;
        rule.Description     = dto.Description;
        rule.IsActive        = dto.IsActive;
        rule.UpdatedAt       = DateTime.UtcNow;

        await db.SaveChangesAsync();

        InvalidateCache();
        _logger.LogInformation("IP restriction rule updated: {Id}", id);

        return _mapper.Map<IpRestrictionRuleDto>(rule);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var rule = await db.Set<IpRestrictionRule>().FirstOrDefaultAsync(r => r.Id == id);
        if (rule == null) return false;

        rule.IsDeleted = true;
        rule.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        InvalidateCache();
        _logger.LogInformation("IP restriction rule deleted: {Id}", id);

        return true;
    }

    public async Task<List<IpRestrictionRule>> GetActiveRulesAsync()
    {
        if (_cache.TryGetValue(ActiveRulesCacheKey, out List<IpRestrictionRule>? cached) && cached is not null)
        {
            return cached;
        }

        var db = _dbContextAccessor.GetDbContext();
        var rules = await db.Set<IpRestrictionRule>()
            .Where(r => r.IsActive)
            .AsNoTracking()
            .ToListAsync();

        _cache.Set(ActiveRulesCacheKey, rules, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1),
            Size = 1
        });

        return rules;
    }

    private void InvalidateCache() => _cache.Remove(ActiveRulesCacheKey);

    /// <summary>Safety check: localhost/loopback addresses can never be added as a BLOCK rule, so this
    /// dev environment (and any single-box deployment hitting the API from the same machine) can never be
    /// accidentally locked out.</summary>
    private static void ValidateNotLocalhost(string ipOrCidr, bool isAllowed)
    {
        if (isAllowed) return; // allow-rules for localhost are fine

        var candidate = ipOrCidr.Trim().Split('/')[0]; // strip CIDR suffix if present
        var localhostAddresses = new[] { "127.0.0.1", "::1", "localhost", "0.0.0.0", "::" };

        if (localhostAddresses.Contains(candidate, StringComparer.OrdinalIgnoreCase)
            || candidate.StartsWith("127."))
        {
            throw new InvalidOperationException(
                "Refusing to create a block-rule for a localhost/loopback address — this would risk locking out this server itself.");
        }
    }
}
