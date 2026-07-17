using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Coupon;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class CouponService : ICouponService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<CouponService> _logger;

    private static readonly string[] ValidDiscountTypes  = Enum.GetNames(typeof(DiscountType));
    private static readonly string[] ValidPromotionTypes = Enum.GetNames(typeof(PromotionType));

    public CouponService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<CouponService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<CouponDto?> GetByIdAsync(int id)
    {
        var coupon = await _unitOfWork.Coupons.GetByIdWithBranchAsync(id);
        return coupon == null ? null : _mapper.Map<CouponDto>(coupon);
    }

    public async Task<PagedResult<CouponDto>> GetPagedAsync(CouponFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Coupons.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<CouponDto>
        {
            Items = _mapper.Map<List<CouponDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<CouponDto> CreateAsync(CreateCouponDto dto)
    {
        await ValidateInputAsync(dto);

        var code = dto.Code.Trim().ToUpperInvariant();
        var existing = await _unitOfWork.Coupons.GetByCodeAsync(code);
        if (existing != null)
        {
            throw new InvalidOperationException("A coupon with this code already exists");
        }

        var coupon = _mapper.Map<Coupon>(dto);
        coupon.Code       = code;
        coupon.UsedCount  = 0;
        coupon.CreatedAt  = DateTime.UtcNow;
        coupon.UpdatedAt  = DateTime.UtcNow;
        coupon.IsDeleted  = false;

        await _unitOfWork.Coupons.AddAsync(coupon);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Coupon created: {Code}", coupon.Code);

        var created = await _unitOfWork.Coupons.GetByIdWithBranchAsync(coupon.Id);
        return _mapper.Map<CouponDto>(created);
    }

    public async Task<CouponDto> UpdateAsync(int id, CreateCouponDto dto)
    {
        var coupon = await _unitOfWork.Coupons.GetByIdAsync(id);
        if (coupon == null)
        {
            throw new KeyNotFoundException($"Coupon with ID {id} not found");
        }

        await ValidateInputAsync(dto);

        var code = dto.Code.Trim().ToUpperInvariant();
        var existing = await _unitOfWork.Coupons.GetByCodeAsync(code);
        if (existing != null && existing.Id != id)
        {
            throw new InvalidOperationException("A coupon with this code already exists");
        }

        coupon.Code                  = code;
        coupon.Description           = dto.Description;
        coupon.DiscountType          = dto.DiscountType;
        coupon.DiscountValue         = dto.DiscountValue;
        coupon.MinOrderAmount        = dto.MinOrderAmount;
        coupon.MaxDiscountAmount     = dto.MaxDiscountAmount;
        coupon.StartDate             = dto.StartDate;
        coupon.EndDate                = dto.EndDate;
        coupon.UsageLimit            = dto.UsageLimit;
        coupon.UsageLimitPerCustomer = dto.UsageLimitPerCustomer;
        coupon.PromotionType         = dto.PromotionType;
        coupon.BranchId              = dto.BranchId;
        coupon.IsActive              = dto.IsActive;
        coupon.UpdatedAt             = DateTime.UtcNow;

        await _unitOfWork.Coupons.UpdateAsync(coupon);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Coupon updated: {Id}", id);

        var updated = await _unitOfWork.Coupons.GetByIdWithBranchAsync(id);
        return _mapper.Map<CouponDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var coupon = await _unitOfWork.Coupons.GetByIdAsync(id);
        if (coupon == null) return false;

        coupon.IsDeleted = true;
        coupon.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Coupons.UpdateAsync(coupon);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Coupon deleted: {Id}", id);

        return true;
    }

    public async Task<CouponValidationResultDto> ValidateAsync(string code, int? branchId, decimal subTotal, int? customerId)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Invalid("Coupon code is required");
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        var coupon = await _unitOfWork.Coupons.GetByCodeAsync(normalizedCode);

        if (coupon == null)
        {
            return Invalid("Coupon code not found");
        }

        if (!coupon.IsActive)
        {
            return Invalid("This coupon is no longer active");
        }

        var now = DateTime.UtcNow;
        if (now < coupon.StartDate || now > coupon.EndDate)
        {
            return Invalid("This coupon is not valid at this time");
        }

        if (coupon.BranchId.HasValue && branchId.HasValue && coupon.BranchId.Value != branchId.Value)
        {
            return Invalid("This coupon is not valid for the selected branch");
        }

        if (coupon.MinOrderAmount.HasValue && subTotal < coupon.MinOrderAmount.Value)
        {
            return Invalid($"Minimum order amount of {coupon.MinOrderAmount.Value:0.00} required for this coupon");
        }

        if (coupon.UsageLimit.HasValue && coupon.UsedCount >= coupon.UsageLimit.Value)
        {
            return Invalid("This coupon has reached its usage limit");
        }

        if (coupon.UsageLimitPerCustomer.HasValue)
        {
            if (!customerId.HasValue)
            {
                return Invalid("This coupon requires a registered customer to redeem");
            }

            var db = _dbContextAccessor.GetDbContext();
            var customerUsageCount = await db.Set<CouponRedemption>()
                .CountAsync(r => r.CouponId == coupon.Id && r.CustomerId == customerId.Value);

            if (customerUsageCount >= coupon.UsageLimitPerCustomer.Value)
            {
                return Invalid("You have already used this coupon the maximum number of times");
            }
        }

        var needsManualVerification = coupon.PromotionType is nameof(PromotionType.BOGO) or nameof(PromotionType.HAPPY_HOUR);

        var discountAmount = CalculateDiscount(coupon, subTotal);

        return new CouponValidationResultDto
        {
            IsValid        = true,
            Message        = needsManualVerification
                ? "Coupon date window valid — BOGO/Happy-Hour item logic needs manual POS verification"
                : "Coupon is valid",
            DiscountAmount = discountAmount,
            Coupon         = _mapper.Map<CouponDto>(coupon),
            NeedsManualVerification = needsManualVerification
        };
    }

    /// <summary>Computes discount from DiscountType/DiscountValue, capped by MaxDiscountAmount and never exceeding
    /// the subtotal. BOGO/HAPPY_HOUR use the same PERCENT/FIXED calculation as a reasonable default since full
    /// item-doubling / time-of-day logic isn't automated (see NeedsManualVerification flag).</summary>
    private static decimal CalculateDiscount(Coupon coupon, decimal subTotal)
    {
        var discount = coupon.DiscountType == DiscountType.PERCENT.ToString()
            ? Math.Round(subTotal * (coupon.DiscountValue / 100m), 2)
            : coupon.DiscountValue;

        if (coupon.MaxDiscountAmount.HasValue)
        {
            discount = Math.Min(discount, coupon.MaxDiscountAmount.Value);
        }

        return Math.Max(0, Math.Min(discount, subTotal));
    }

    private static CouponValidationResultDto Invalid(string message) => new()
    {
        IsValid = false,
        Message = message,
        DiscountAmount = 0
    };

    private async Task ValidateInputAsync(CreateCouponDto dto)
    {
        if (!ValidDiscountTypes.Contains(dto.DiscountType))
        {
            throw new InvalidOperationException($"Discount type must be one of: {string.Join(", ", ValidDiscountTypes)}");
        }

        if (!ValidPromotionTypes.Contains(dto.PromotionType))
        {
            throw new InvalidOperationException($"Promotion type must be one of: {string.Join(", ", ValidPromotionTypes)}");
        }

        if (dto.EndDate < dto.StartDate)
        {
            throw new InvalidOperationException("End date must be on or after the start date");
        }

        if (dto.DiscountValue <= 0)
        {
            throw new InvalidOperationException("Discount value must be greater than zero");
        }

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new InvalidOperationException("Selected branch was not found");
            }
        }
    }
}
