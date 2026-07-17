using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Coupon;

namespace Uyteck.Application.Services.Interfaces;

public interface ICouponService
{
    Task<CouponDto?> GetByIdAsync(int id);
    Task<PagedResult<CouponDto>> GetPagedAsync(CouponFilterDto filter);
    Task<CouponDto> CreateAsync(CreateCouponDto dto);
    Task<CouponDto> UpdateAsync(int id, CreateCouponDto dto);
    Task<bool> DeleteAsync(int id);

    /// <summary>Validates a coupon code against branch/subtotal/customer usage rules and computes the discount amount.
    /// Does NOT record a redemption or increment UsedCount — that happens on successful checkout.</summary>
    Task<CouponValidationResultDto> ValidateAsync(string code, int? branchId, decimal subTotal, int? customerId);
}
