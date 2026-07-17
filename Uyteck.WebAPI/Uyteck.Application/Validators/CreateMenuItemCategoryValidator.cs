using Uyteck.Application.DTOs.MenuItemCategory;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateMenuItemCategoryValidator : AbstractValidator<CreateMenuItemCategoryDto>
{
    public CreateMenuItemCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Display order cannot be negative");
    }
}
