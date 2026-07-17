using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.TaxRule;

namespace Uyteck.Application.Services.Interfaces;

public interface ITaxRuleService
{
    Task<TaxRuleDto?> GetByIdAsync(int id);
    Task<List<TaxRuleDto>> GetAllAsync(int? branchId = null);
    Task<TaxRuleDto> CreateAsync(CreateTaxRuleDto dto);
    Task<TaxRuleDto> UpdateAsync(int id, CreateTaxRuleDto dto);
    Task<bool> DeleteAsync(int id);

    /// <summary>Pure calculator — computes tax/VAT/service-charge amounts for the given subtotal using the
    /// selected rule IDs. Does not touch any Order; the POS screen may optionally call this to auto-fill
    /// its existing tax/VAT input fields, but OrderService/checkout logic is not modified by this endpoint.</summary>
    Task<ComputeTaxResultDto> ComputeAsync(ComputeTaxDto dto);
}
