using Uyteck.Application.DTOs.Expense;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateExpenseValidator : AbstractValidator<CreateExpenseDto>
{
    public CreateExpenseValidator()
    {
        RuleFor(x => x.ExpenseCategoryId).GreaterThan(0).WithMessage("Expense category is required");
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Branch is required");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Amount must be greater than zero");
        RuleFor(x => x.Description).MaximumLength(500).WithMessage("Description cannot exceed 500 characters");

        RuleFor(x => x.RecurrenceFrequency)
            .NotEmpty().WithMessage("Recurrence frequency is required when the expense is recurring")
            .Must(v => new[] { "WEEKLY", "MONTHLY", "YEARLY" }.Contains(v))
            .WithMessage("Invalid recurrence frequency")
            .When(x => x.IsRecurring);
    }
}

public class UpdateExpenseValidator : AbstractValidator<UpdateExpenseDto>
{
    public UpdateExpenseValidator()
    {
        RuleFor(x => x.ExpenseCategoryId).GreaterThan(0).WithMessage("Expense category is required");
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Branch is required");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Amount must be greater than zero");
        RuleFor(x => x.Description).MaximumLength(500).WithMessage("Description cannot exceed 500 characters");

        RuleFor(x => x.RecurrenceFrequency)
            .NotEmpty().WithMessage("Recurrence frequency is required when the expense is recurring")
            .Must(v => new[] { "WEEKLY", "MONTHLY", "YEARLY" }.Contains(v))
            .WithMessage("Invalid recurrence frequency")
            .When(x => x.IsRecurring);
    }
}
