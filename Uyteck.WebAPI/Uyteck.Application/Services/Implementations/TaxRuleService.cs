using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.TaxRule;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>CRUD + a pure ComputeAsync calculator. No dedicated repository exists — TaxRule has no
/// paging/complex filtering requirement (small lookup table), so this uses the generic
/// IUnitOfWork.Repository&lt;T&gt;() + IDbContextAccessor directly, mirroring PurchaseReturnService.</summary>
public class TaxRuleService : ITaxRuleService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<TaxRuleService> _logger;

    public TaxRuleService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<TaxRuleService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    private IQueryable<TaxRule> DetailsQuery() =>
        _dbContextAccessor.GetDbContext().Set<TaxRule>().Include(t => t.Branch);

    public async Task<TaxRuleDto?> GetByIdAsync(int id)
    {
        var rule = await DetailsQuery().FirstOrDefaultAsync(t => t.Id == id);
        return rule == null ? null : _mapper.Map<TaxRuleDto>(rule);
    }

    public async Task<List<TaxRuleDto>> GetAllAsync(int? branchId = null)
    {
        var query = DetailsQuery();

        // A rule applies to a branch if it's global (BranchId == null) or scoped to that exact branch.
        if (branchId.HasValue)
        {
            query = query.Where(t => t.BranchId == null || t.BranchId == branchId.Value);
        }

        var rules = await query
            .OrderByDescending(t => t.IsDefault)
            .ThenBy(t => t.Name)
            .ToListAsync();

        return _mapper.Map<List<TaxRuleDto>>(rules);
    }

    public async Task<TaxRuleDto> CreateAsync(CreateTaxRuleDto dto)
    {
        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new KeyNotFoundException($"Branch with ID {dto.BranchId} not found");
            }
        }

        if (!Enum.TryParse<TaxRuleType>(dto.RuleType, out _))
        {
            throw new InvalidOperationException($"Unknown rule type: {dto.RuleType}");
        }

        var rule = new TaxRule
        {
            Name        = dto.Name,
            RuleType    = dto.RuleType,
            RatePercent = dto.RatePercent,
            BranchId    = dto.BranchId,
            IsDefault   = dto.IsDefault,
            IsActive    = dto.IsActive,
            CreatedAt   = DateTime.UtcNow,
            UpdatedAt   = DateTime.UtcNow,
            IsDeleted   = false
        };

        if (rule.IsDefault)
        {
            await ClearOtherDefaultsAsync(rule.BranchId, excludeId: null);
        }

        var db = _dbContextAccessor.GetDbContext();
        db.Set<TaxRule>().Add(rule);
        await db.SaveChangesAsync();

        _logger.LogInformation("Tax rule created: {Name}", rule.Name);

        var created = await DetailsQuery().FirstOrDefaultAsync(t => t.Id == rule.Id);
        return _mapper.Map<TaxRuleDto>(created);
    }

    public async Task<TaxRuleDto> UpdateAsync(int id, CreateTaxRuleDto dto)
    {
        var db = _dbContextAccessor.GetDbContext();
        var rule = await db.Set<TaxRule>().FirstOrDefaultAsync(t => t.Id == id);
        if (rule == null)
        {
            throw new KeyNotFoundException($"Tax rule with ID {id} not found");
        }

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new KeyNotFoundException($"Branch with ID {dto.BranchId} not found");
            }
        }

        if (!Enum.TryParse<TaxRuleType>(dto.RuleType, out _))
        {
            throw new InvalidOperationException($"Unknown rule type: {dto.RuleType}");
        }

        rule.Name        = dto.Name;
        rule.RuleType     = dto.RuleType;
        rule.RatePercent = dto.RatePercent;
        rule.BranchId    = dto.BranchId;
        rule.IsDefault   = dto.IsDefault;
        rule.IsActive    = dto.IsActive;
        rule.UpdatedAt   = DateTime.UtcNow;

        if (rule.IsDefault)
        {
            await ClearOtherDefaultsAsync(rule.BranchId, excludeId: rule.Id);
        }

        await db.SaveChangesAsync();

        _logger.LogInformation("Tax rule updated: {Id}", id);

        var updated = await DetailsQuery().FirstOrDefaultAsync(t => t.Id == id);
        return _mapper.Map<TaxRuleDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var rule = await db.Set<TaxRule>().FirstOrDefaultAsync(t => t.Id == id);
        if (rule == null) return false;

        rule.IsDeleted = true;
        rule.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Tax rule deleted: {Id}", id);

        return true;
    }

    public async Task<ComputeTaxResultDto> ComputeAsync(ComputeTaxDto dto)
    {
        var db = _dbContextAccessor.GetDbContext();

        var rules = await db.Set<TaxRule>()
            .Where(t => dto.RuleIds.Contains(t.Id) && t.IsDeleted == false && t.IsActive)
            .ToListAsync();

        var result = new ComputeTaxResultDto { Subtotal = dto.Subtotal };

        foreach (var rule in rules)
        {
            var amount = Math.Round(dto.Subtotal * rule.RatePercent / 100m, 2);
            result.Items.Add(new ComputeTaxResultItemDto
            {
                RuleId      = rule.Id,
                Name        = rule.Name,
                RuleType    = rule.RuleType,
                RatePercent = rule.RatePercent,
                Amount      = amount
            });
        }

        result.GrandTotalTax = result.Items.Sum(i => i.Amount);
        return result;
    }

    /// <summary>Only one IsDefault=true rule per branch scope (branch-specific defaults and the global
    /// default are tracked separately, mirroring how BranchId itself scopes a rule).</summary>
    private async Task ClearOtherDefaultsAsync(int? branchId, int? excludeId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var others = await db.Set<TaxRule>()
            .Where(t => t.IsDeleted == false && t.IsDefault && t.BranchId == branchId && t.Id != excludeId)
            .ToListAsync();

        foreach (var other in others)
        {
            other.IsDefault = false;
            other.UpdatedAt = DateTime.UtcNow;
        }
    }
}
