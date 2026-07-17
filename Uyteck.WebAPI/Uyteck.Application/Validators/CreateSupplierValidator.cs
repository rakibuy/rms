using Uyteck.Application.DTOs.Supplier;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateSupplierValidator : AbstractValidator<CreateSupplierDto>
{
    public CreateSupplierValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required")
            .MaximumLength(150).WithMessage("Company name cannot exceed 150 characters");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("A valid email address is required")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
