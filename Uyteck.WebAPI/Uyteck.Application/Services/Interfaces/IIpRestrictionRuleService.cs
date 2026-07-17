using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.IpRestriction;

namespace Uyteck.Application.Services.Interfaces;

public interface IIpRestrictionRuleService
{
    Task<IpRestrictionRuleDto?> GetByIdAsync(int id);
    Task<PagedResult<IpRestrictionRuleDto>> GetPagedAsync(IpRestrictionRuleFilterDto filter);
    Task<IpRestrictionRuleDto> CreateAsync(CreateIpRestrictionRuleDto dto);
    Task<IpRestrictionRuleDto> UpdateAsync(int id, CreateIpRestrictionRuleDto dto);
    Task<bool> DeleteAsync(int id);

    /// <summary>Used by IpRestrictionMiddleware on every request. Returns an empty list when no active
    /// rule exists, which is the built-in "off by default" safety switch.</summary>
    Task<List<Uyteck.Core.Entities.IpRestrictionRule>> GetActiveRulesAsync();
}
