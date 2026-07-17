using Uyteck.Application.DTOs.Addon;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateAddonValidator : AbstractValidator<CreateAddonDto>
{
    public CreateAddonValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Addon name is required")
            .MaximumLength(100).WithMessage("Addon name cannot exceed 100 characters");

        RuleFor(x => x.ExtraPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Extra price cannot be negative");
    }
}
