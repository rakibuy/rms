using Uyteck.Application.DTOs.MenuItem;
using Uyteck.Core.Entities;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateMenuItemValidator : AbstractValidator<CreateMenuItemDto>
{
    private static readonly string[] ValidAvailability = Enum.GetNames(typeof(MenuItemAvailability));

    public CreateMenuItemValidator()
    {
        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("Category is required");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Item name is required")
            .MaximumLength(150).WithMessage("Item name cannot exceed 150 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Price cannot be negative");

        RuleFor(x => x.CostPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Cost price cannot be negative");

        RuleFor(x => x.TaxPercent)
            .InclusiveBetween(0, 100).WithMessage("Tax percent must be between 0 and 100");

        RuleFor(x => x.VatPercent)
            .InclusiveBetween(0, 100).WithMessage("VAT percent must be between 0 and 100");

        RuleFor(x => x.Availability)
            .Must(a => ValidAvailability.Contains(a))
            .WithMessage($"Availability must be one of: {string.Join(", ", ValidAvailability)}");

        RuleForEach(x => x.Variants).ChildRules(variant =>
        {
            variant.RuleFor(v => v.Name)
                .NotEmpty().WithMessage("Variant name is required")
                .MaximumLength(100).WithMessage("Variant name cannot exceed 100 characters");

            variant.RuleFor(v => v.Price)
                .GreaterThanOrEqualTo(0).WithMessage("Variant price cannot be negative");
        });
    }
}
