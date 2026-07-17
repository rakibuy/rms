using Uyteck.Application.DTOs.Reservation;
using Uyteck.Core.Entities;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateReservationValidator : AbstractValidator<CreateReservationDto>
{
    private static readonly string[] ValidStatuses = Enum.GetNames(typeof(ReservationStatus));

    public CreateReservationValidator()
    {
        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("Customer name is required")
            .MaximumLength(150).WithMessage("Customer name cannot exceed 150 characters");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone is required")
            .MaximumLength(20).WithMessage("Phone cannot exceed 20 characters");

        RuleFor(x => x.ReservationDateTime)
            .NotEmpty().WithMessage("Reservation date/time is required");

        RuleFor(x => x.Guests)
            .GreaterThan(0).WithMessage("Guests must be greater than 0");

        RuleFor(x => x.Notes)
            .MaximumLength(1000).WithMessage("Notes cannot exceed 1000 characters");

        RuleFor(x => x.Status)
            .Must(s => ValidStatuses.Contains(s))
            .WithMessage($"Status must be one of: {string.Join(", ", ValidStatuses)}");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");
    }
}

public class UpdateReservationStatusValidator : AbstractValidator<UpdateReservationStatusDto>
{
    private static readonly string[] ValidStatuses = Enum.GetNames(typeof(ReservationStatus));

    public UpdateReservationStatusValidator()
    {
        RuleFor(x => x.Status)
            .Must(s => ValidStatuses.Contains(s))
            .WithMessage($"Status must be one of: {string.Join(", ", ValidStatuses)}");
    }
}
