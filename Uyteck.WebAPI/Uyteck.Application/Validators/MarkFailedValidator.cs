using Uyteck.Application.DTOs.Delivery;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class MarkFailedValidator : AbstractValidator<MarkFailedDto>
{
    public MarkFailedValidator()
    {
        RuleFor(x => x.FailureReason)
            .NotEmpty().WithMessage("Failure reason is required")
            .MaximumLength(500).WithMessage("Failure reason cannot exceed 500 characters");
    }
}
