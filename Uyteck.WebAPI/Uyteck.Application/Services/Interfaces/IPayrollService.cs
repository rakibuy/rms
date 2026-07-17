using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Payroll;

namespace Uyteck.Application.Services.Interfaces;

public interface IPayrollService
{
    Task<PayrollDto?> GetByIdAsync(int id);
    Task<PagedResult<PayrollDto>> GetPagedAsync(PayrollFilterDto filter);

    /// <summary>Generates DRAFT payroll rows for every active employee (optionally scoped to a branch)
    /// that doesn't already have a payroll row for the given period.</summary>
    Task<GeneratePayrollResultDto> GenerateAsync(GeneratePayrollDto dto);

    Task<PayrollDto> ApproveAsync(int id);
    Task<PayrollDto> MarkPaidAsync(int id);
    Task<PayrollDto> AdjustAsync(int id, AdjustPayrollDto dto);
}
