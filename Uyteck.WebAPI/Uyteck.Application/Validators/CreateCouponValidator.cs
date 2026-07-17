using Uyteck.Application.DTOs.Coupon;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateCouponValidator : AbstractValidator<CreateCouponDto>
{
    public CreateCouponValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Coupon code is required")
            .MaximumLength(50).WithMessage("Coupon code cannot exceed 50 characters");

        RuleFor(x => x.DiscountType)
            .NotEmpty().WithMessage("Discount type is required");

        RuleFor(x => x.DiscountValue)
            .GreaterThan(0).WithMessage("Discount value must be greater than zero");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date must be on or after the start date");

        RuleFor(x => x.UsageLimit)
            .GreaterThan(0).WithMessage("Usage limit must be greater than zero")
            .When(x => x.UsageLimit.HasValue);

        RuleFor(x => x.UsageLimitPerCustomer)
            .GreaterThan(0).WithMessage("Usage limit per customer must be greater than zero")
            .When(x => x.UsageLimitPerCustomer.HasValue);
    }
}
