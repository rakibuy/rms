using Uyteck.Application.DTOs.LeaveRequest;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateLeaveRequestValidator : AbstractValidator<CreateLeaveRequestDto>
{
    public CreateLeaveRequestValidator()
    {
        RuleFor(x => x.EmployeeProfileId)
            .GreaterThan(0).WithMessage("Employee is required");

        RuleFor(x => x.LeaveType)
            .NotEmpty().WithMessage("Leave type is required")
            .Must(v => new[] { "SICK", "CASUAL", "ANNUAL", "UNPAID", "OTHER" }.Contains(v))
            .WithMessage("Invalid leave type");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date cannot be before start date");

        RuleFor(x => x.Reason)
            .MaximumLength(500).WithMessage("Reason cannot exceed 500 characters");
    }
}
