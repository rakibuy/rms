using Uyteck.Application.DTOs.Shift;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateShiftValidator : AbstractValidator<CreateShiftDto>
{
    public CreateShiftValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(50).WithMessage("Name cannot exceed 50 characters");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime).WithMessage("End time must be after start time");
    }
}

public class CreateShiftAssignmentValidator : AbstractValidator<CreateShiftAssignmentDto>
{
    public CreateShiftAssignmentValidator()
    {
        RuleFor(x => x.EmployeeProfileId)
            .GreaterThan(0).WithMessage("Employee is required");

        RuleFor(x => x.ShiftId)
            .GreaterThan(0).WithMessage("Shift is required");
    }
}
