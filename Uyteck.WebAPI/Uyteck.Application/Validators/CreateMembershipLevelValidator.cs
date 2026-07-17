using Uyteck.Application.DTOs.MembershipLevel;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateMembershipLevelValidator : AbstractValidator<CreateMembershipLevelDto>
{
    public CreateMembershipLevelValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(50).WithMessage("Name cannot exceed 50 characters");

        RuleFor(x => x.MinPointsRequired)
            .GreaterThanOrEqualTo(0).WithMessage("Minimum points required cannot be negative");

        RuleFor(x => x.DiscountPercent)
            .InclusiveBetween(0, 100).WithMessage("Discount percent must be between 0 and 100");
    }
}
