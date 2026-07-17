using Uyteck.Application.DTOs.Payroll;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class GeneratePayrollValidator : AbstractValidator<GeneratePayrollDto>
{
    public GeneratePayrollValidator()
    {
        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12");

        RuleFor(x => x.Year)
            .GreaterThanOrEqualTo(2000).WithMessage("Year is invalid");
    }
}

public class AdjustPayrollValidator : AbstractValidator<AdjustPayrollDto>
{
    public AdjustPayrollValidator()
    {
        RuleFor(x => x.Deductions)
            .GreaterThanOrEqualTo(0).WithMessage("Deductions cannot be negative");

        RuleFor(x => x.Bonus)
            .GreaterThanOrEqualTo(0).WithMessage("Bonus cannot be negative");
    }
}
