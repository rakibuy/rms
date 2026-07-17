using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Payroll;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Generates an APPROXIMATE payroll — a real accounting/payroll engine (tax, statutory deductions,
/// multi-currency, etc.) is out of scope for this phase and is expected to be built properly in
/// Phase 9. The formula here is intentionally simple and fully documented below so it can be
/// replaced without guessing at the original intent:
///
///   WorkingDaysPerMonth = AppSetting "Payroll:WorkingDaysPerMonth" (default 26)
///   PerDayRate          = BasicSalary / WorkingDaysPerMonth
///   Deductions          = COUNT(Attendance rows in the period with Status = ABSENT) * PerDayRate
///                         (approved leave does NOT dock pay unless the leave itself was UNPAID —
///                          ON_LEAVE attendance rows are therefore excluded from deductions here;
///                          modeling per-leave-type deductions precisely is left to Phase 9)
///   OvertimeAmount      = SUM(Attendance.OvertimeHours in the period) * EffectiveHourlyRate
///                         where EffectiveHourlyRate = EmployeeProfile.HourlyRate
///                               ?? (BasicSalary / WorkingDaysPerMonth / 8)   -- derived fallback: per-day rate / 8h
///   NetSalary           = BasicSalary - Deductions + OvertimeAmount + Bonus
/// </summary>
public class PayrollService : IPayrollService
{
    private const decimal DefaultWorkingDaysPerMonth = 26m;
    private const decimal StandardWorkDayHours = 8m;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<PayrollService> _logger;

    public PayrollService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<PayrollService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<PayrollDto?> GetByIdAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var payroll = await DetailsQuery(db).FirstOrDefaultAsync(p => p.Id == id);
        return payroll == null ? null : _mapper.Map<PayrollDto>(payroll);
    }

    public async Task<PagedResult<PayrollDto>> GetPagedAsync(PayrollFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();
        var query = DetailsQuery(db).AsQueryable();

        if (filter.EmployeeProfileId.HasValue)
        {
            query = query.Where(p => p.EmployeeProfileId == filter.EmployeeProfileId.Value);
        }

        if (filter.BranchId.HasValue)
        {
            query = query.Where(p => p.EmployeeProfile.BranchId == filter.BranchId.Value);
        }

        if (filter.PeriodMonth.HasValue)
        {
            query = query.Where(p => p.PeriodMonth == filter.PeriodMonth.Value);
        }

        if (filter.PeriodYear.HasValue)
        {
            query = query.Where(p => p.PeriodYear == filter.PeriodYear.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(p => p.Status == filter.Status);
        }

        query = !string.IsNullOrWhiteSpace(filter.SortField)
            ? query.ApplyDynamicSort(filter.SortField, filter.SortOrder < 0)
            : query.OrderByDescending(p => p.PeriodYear).ThenByDescending(p => p.PeriodMonth);

        var paged = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<PayrollDto>
        {
            Items = _mapper.Map<List<PayrollDto>>(paged.Items),
            TotalCount = paged.TotalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<GeneratePayrollResultDto> GenerateAsync(GeneratePayrollDto dto)
    {
        if (dto.Month is < 1 or > 12)
        {
            throw new InvalidOperationException("Month must be between 1 and 12");
        }

        var db = _dbContextAccessor.GetDbContext();
        var workingDaysPerMonth = await GetWorkingDaysPerMonthAsync(db);

        var periodStart = new DateTime(dto.Year, dto.Month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);

        var employeesQuery = db.Set<EmployeeProfile>()
            .Where(e => e.IsDeleted == false && e.IsActive)
            .AsQueryable();

        if (dto.BranchId.HasValue)
        {
            employeesQuery = employeesQuery.Where(e => e.BranchId == dto.BranchId.Value);
        }

        var employees = await employeesQuery.ToListAsync();

        var existingEmployeeIds = await db.Set<Payroll>()
            .Where(p => p.PeriodMonth == dto.Month && p.PeriodYear == dto.Year)
            .Select(p => p.EmployeeProfileId)
            .ToListAsync();
        var existingSet = existingEmployeeIds.ToHashSet();

        var result = new GeneratePayrollResultDto();

        foreach (var employee in employees)
        {
            if (existingSet.Contains(employee.Id))
            {
                result.SkippedCount++;
                continue;
            }

            var attendanceInPeriod = await db.Set<Attendance>()
                .Where(a => a.EmployeeProfileId == employee.Id && a.Date >= periodStart && a.Date <= periodEnd)
                .ToListAsync();

            var absentDays = attendanceInPeriod.Count(a => a.Status == AttendanceStatus.ABSENT.ToString());
            var totalOvertimeHours = attendanceInPeriod.Sum(a => a.OvertimeHours);

            var perDayRate = workingDaysPerMonth > 0 ? employee.BasicSalary / workingDaysPerMonth : 0;
            var deductions = Math.Round(absentDays * perDayRate, 2);

            var effectiveHourlyRate = employee.HourlyRate ?? (perDayRate / StandardWorkDayHours);
            var overtimeAmount = Math.Round(totalOvertimeHours * effectiveHourlyRate, 2);

            var netSalary = employee.BasicSalary - deductions + overtimeAmount;

            var payroll = new Payroll
            {
                EmployeeProfileId = employee.Id,
                PeriodMonth       = dto.Month,
                PeriodYear        = dto.Year,
                BasicSalary       = employee.BasicSalary,
                OvertimeAmount    = overtimeAmount,
                Deductions        = deductions,
                Bonus             = 0,
                NetSalary         = netSalary,
                Status            = PayrollStatus.DRAFT.ToString(),
                CreatedAt         = DateTime.UtcNow,
                UpdatedAt         = DateTime.UtcNow
            };

            db.Set<Payroll>().Add(payroll);
            result.GeneratedCount++;
        }

        await db.SaveChangesAsync();

        _logger.LogInformation(
            "Payroll generated for {Month}/{Year}: {Generated} created, {Skipped} skipped (already existed)",
            dto.Month, dto.Year, result.GeneratedCount, result.SkippedCount);

        var generatedPayrolls = await DetailsQuery(db)
            .Where(p => p.PeriodMonth == dto.Month && p.PeriodYear == dto.Year)
            .Where(p => dto.BranchId == null || p.EmployeeProfile.BranchId == dto.BranchId.Value)
            .ToListAsync();

        result.Payrolls = _mapper.Map<List<PayrollDto>>(generatedPayrolls);
        return result;
    }

    public async Task<PayrollDto> ApproveAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var payroll = await GetRequiredAsync(db, id);

        if (payroll.Status != PayrollStatus.DRAFT.ToString())
        {
            throw new InvalidOperationException("Only draft payroll records can be approved");
        }

        payroll.Status    = PayrollStatus.APPROVED.ToString();
        payroll.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Payroll {Id} approved", id);

        return await LoadDtoAsync(db, id);
    }

    public async Task<PayrollDto> MarkPaidAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var payroll = await GetRequiredAsync(db, id);

        if (payroll.Status != PayrollStatus.APPROVED.ToString())
        {
            throw new InvalidOperationException("Only approved payroll records can be marked as paid");
        }

        payroll.Status    = PayrollStatus.PAID.ToString();
        payroll.PaidAt    = DateTime.UtcNow;
        payroll.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Payroll {Id} marked as paid", id);

        return await LoadDtoAsync(db, id);
    }

    public async Task<PayrollDto> AdjustAsync(int id, AdjustPayrollDto dto)
    {
        var db = _dbContextAccessor.GetDbContext();
        var payroll = await GetRequiredAsync(db, id);

        if (payroll.Status != PayrollStatus.DRAFT.ToString())
        {
            throw new InvalidOperationException("Only draft payroll records can be adjusted");
        }

        payroll.Deductions = dto.Deductions;
        payroll.Bonus      = dto.Bonus;
        payroll.NetSalary  = payroll.BasicSalary - payroll.Deductions + payroll.OvertimeAmount + payroll.Bonus;
        payroll.UpdatedAt  = DateTime.UtcNow;

        await db.SaveChangesAsync();

        _logger.LogInformation("Payroll {Id} adjusted (deductions {Deductions}, bonus {Bonus})", id, dto.Deductions, dto.Bonus);

        return await LoadDtoAsync(db, id);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private static IQueryable<Payroll> DetailsQuery(Microsoft.EntityFrameworkCore.DbContext db) =>
        db.Set<Payroll>()
            .Include(p => p.EmployeeProfile).ThenInclude(e => e.User);

    private static async Task<Payroll> GetRequiredAsync(Microsoft.EntityFrameworkCore.DbContext db, int id)
    {
        var payroll = await db.Set<Payroll>().FirstOrDefaultAsync(p => p.Id == id);
        if (payroll == null)
        {
            throw new KeyNotFoundException($"Payroll with ID {id} not found");
        }
        return payroll;
    }

    private async Task<PayrollDto> LoadDtoAsync(Microsoft.EntityFrameworkCore.DbContext db, int id)
    {
        var reloaded = await DetailsQuery(db).FirstAsync(p => p.Id == id);
        return _mapper.Map<PayrollDto>(reloaded);
    }

    private static async Task<decimal> GetWorkingDaysPerMonthAsync(Microsoft.EntityFrameworkCore.DbContext db)
    {
        var value = await db.Set<AppSetting>()
            .Where(s => s.Category == "Payroll" && s.SettingKey == "Payroll:WorkingDaysPerMonth" && s.IsDeleted == false)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync();

        return decimal.TryParse(value, out var parsed) && parsed > 0 ? parsed : DefaultWorkingDaysPerMonth;
    }
}
