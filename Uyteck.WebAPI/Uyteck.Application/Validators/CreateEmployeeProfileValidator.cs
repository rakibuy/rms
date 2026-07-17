using Uyteck.Application.DTOs.EmployeeProfile;
using FluentValidation;

namespace Uyteck.Application.Validators;

public class CreateEmployeeProfileValidator : AbstractValidator<CreateEmployeeProfileDto>
{
    public CreateEmployeeProfileValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("A user must be selected");

        RuleFor(x => x.Designation)
            .NotEmpty().WithMessage("Designation is required")
            .MaximumLength(100).WithMessage("Designation cannot exceed 100 characters");

        RuleFor(x => x.BasicSalary)
            .GreaterThanOrEqualTo(0).WithMessage("Basic salary cannot be negative");

        RuleFor(x => x.HourlyRate)
            .GreaterThanOrEqualTo(0).WithMessage("Hourly rate cannot be negative")
            .When(x => x.HourlyRate.HasValue);

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");

        RuleFor(x => x.EmergencyContactPhone)
            .MaximumLength(20).WithMessage("Emergency contact phone cannot exceed 20 characters");
    }
}

public class UpdateEmployeeProfileValidator : AbstractValidator<UpdateEmployeeProfileDto>
{
    public UpdateEmployeeProfileValidator()
    {
        RuleFor(x => x.Designation)
            .NotEmpty().WithMessage("Designation is required")
            .MaximumLength(100).WithMessage("Designation cannot exceed 100 characters");

        RuleFor(x => x.BasicSalary)
            .GreaterThanOrEqualTo(0).WithMessage("Basic salary cannot be negative");

        RuleFor(x => x.HourlyRate)
            .GreaterThanOrEqualTo(0).WithMessage("Hourly rate cannot be negative")
            .When(x => x.HourlyRate.HasValue);

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("Branch is required");
    }
}
