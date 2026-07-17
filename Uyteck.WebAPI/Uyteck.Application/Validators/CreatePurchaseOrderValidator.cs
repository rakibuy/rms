using Uyteck.Application.DTOs.PurchaseOrder;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreatePurchaseOrderValidator : AbstractValidator<CreatePurchaseOrderDto>
{
    public CreatePurchaseOrderValidator()
    {
        RuleFor(x => x.SupplierId)
            .GreaterThan(0).WithMessage("Supplier is required");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("At least one item is required");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.RawMaterialId).GreaterThan(0).WithMessage("Raw material is required");
            item.RuleFor(i => i.QuantityOrdered).GreaterThan(0).WithMessage("Quantity must be greater than zero");
            item.RuleFor(i => i.UnitCost).GreaterThanOrEqualTo(0).WithMessage("Unit cost cannot be negative");
        });
    }
}
