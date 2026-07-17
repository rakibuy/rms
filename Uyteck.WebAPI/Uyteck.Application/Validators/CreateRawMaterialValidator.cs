using Uyteck.Application.DTOs.RawMaterial;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateRawMaterialValidator : AbstractValidator<CreateRawMaterialDto>
{
    public CreateRawMaterialValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(150).WithMessage("Name cannot exceed 150 characters");

        RuleFor(x => x.Unit)
            .NotEmpty().WithMessage("Unit is required")
            .MaximumLength(20).WithMessage("Unit cannot exceed 20 characters");

        RuleFor(x => x.ReorderLevel)
            .GreaterThanOrEqualTo(0).WithMessage("Reorder level cannot be negative");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");
    }
}
