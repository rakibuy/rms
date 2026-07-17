using Uyteck.Application.DTOs.Recipe;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateRecipeValidator : AbstractValidator<CreateRecipeDto>
{
    public CreateRecipeValidator()
    {
        RuleFor(x => x.MenuItemId)
            .GreaterThan(0).WithMessage("Menu item is required");

        RuleFor(x => x.PreparationTimeMinutes)
            .GreaterThan(0).WithMessage("Preparation time must be greater than zero")
            .When(x => x.PreparationTimeMinutes.HasValue);

        RuleForEach(x => x.Ingredients).ChildRules(ingredient =>
        {
            ingredient.RuleFor(i => i.RawMaterialId).GreaterThan(0).WithMessage("Raw material is required");
            ingredient.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero");
        });
    }
}
