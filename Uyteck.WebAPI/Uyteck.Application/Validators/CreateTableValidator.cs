using Uyteck.Application.DTOs.Table;
using Uyteck.Core.Entities;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateTableValidator : AbstractValidator<CreateTableDto>
{
    private static readonly string[] ValidStatuses = Enum.GetNames(typeof(TableStatus));

    public CreateTableValidator()
    {
        RuleFor(x => x.TableNumber)
            .NotEmpty().WithMessage("Table number is required")
            .MaximumLength(20).WithMessage("Table number cannot exceed 20 characters");

        RuleFor(x => x.Capacity)
            .GreaterThan(0).WithMessage("Capacity must be greater than 0");

        RuleFor(x => x.Floor)
            .MaximumLength(50).WithMessage("Floor cannot exceed 50 characters");

        RuleFor(x => x.Area)
            .MaximumLength(50).WithMessage("Area cannot exceed 50 characters");

        RuleFor(x => x.Status)
            .Must(s => ValidStatuses.Contains(s))
            .WithMessage($"Status must be one of: {string.Join(", ", ValidStatuses)}");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");
    }
}
