using Uyteck.Application.DTOs.DeliveryPerson;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateDeliveryPersonValidator : AbstractValidator<CreateDeliveryPersonDto>
{
    public CreateDeliveryPersonValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(150).WithMessage("Name cannot exceed 150 characters");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone is required")
            .MaximumLength(20).WithMessage("Phone cannot exceed 20 characters");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("A valid email is required")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.VehicleInfo)
            .MaximumLength(150).WithMessage("Vehicle info cannot exceed 150 characters");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");
    }
}
