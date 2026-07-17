using Uyteck.Application.DTOs.TaxRule;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateTaxRuleValidator : AbstractValidator<CreateTaxRuleDto>
{
    public CreateTaxRuleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters");

        RuleFor(x => x.RuleType)
            .NotEmpty().WithMessage("Rule type is required")
            .Must(v => new[] { "VAT", "TAX", "SERVICE_CHARGE" }.Contains(v))
            .WithMessage("Rule type must be one of: VAT, TAX, SERVICE_CHARGE");

        RuleFor(x => x.RatePercent)
            .GreaterThanOrEqualTo(0).WithMessage("Rate percent cannot be negative")
            .LessThanOrEqualTo(100).WithMessage("Rate percent cannot exceed 100");
    }
}
