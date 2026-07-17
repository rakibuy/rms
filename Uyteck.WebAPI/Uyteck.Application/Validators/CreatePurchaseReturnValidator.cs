using Uyteck.Application.DTOs.PurchaseReturn;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreatePurchaseReturnValidator : AbstractValidator<CreatePurchaseReturnDto>
{
    public CreatePurchaseReturnValidator()
    {
        RuleFor(x => x.PurchaseOrderId)
            .GreaterThan(0).WithMessage("Purchase order is required");

        RuleFor(x => x.RawMaterialId)
            .GreaterThan(0).WithMessage("Raw material is required");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero");
    }
}
