using Uyteck.Application.DTOs.ExpenseCategory;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateExpenseCategoryValidator : AbstractValidator<CreateExpenseCategoryDto>
{
    public CreateExpenseCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");
    }
}
