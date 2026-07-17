using Uyteck.Application.DTOs.JournalEntry;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateJournalEntryValidator : AbstractValidator<CreateJournalEntryDto>
{
    public CreateJournalEntryValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required")
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");

        RuleFor(x => x.DebitAccountName)
            .NotEmpty().WithMessage("Debit account is required")
            .MaximumLength(100).WithMessage("Debit account cannot exceed 100 characters");

        RuleFor(x => x.CreditAccountName)
            .NotEmpty().WithMessage("Credit account is required")
            .MaximumLength(100).WithMessage("Credit account cannot exceed 100 characters");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero");
    }
}
