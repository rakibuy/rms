using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Shift;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class ShiftService : IShiftService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<ShiftService> _logger;

    public ShiftService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<ShiftService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    // ────────────────────────────────────────────────────────────────────
    // Shift CRUD (small lookup list, no pagination)
    // ────────────────────────────────────────────────────────────────────

    public async Task<ShiftDto?> GetByIdAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var shift = await db.Set<Shift>().Include(s => s.Branch).FirstOrDefaultAsync(s => s.Id == id);
        return shift == null ? null : _mapper.Map<ShiftDto>(shift);
    }

    public async Task<List<ShiftDto>> GetAllAsync()
    {
        var db = _dbContextAccessor.GetDbContext();
        var shifts = await db.Set<Shift>()
            .Include(s => s.Branch)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return _mapper.Map<List<ShiftDto>>(shifts);
    }

    public async Task<ShiftDto> CreateAsync(CreateShiftDto dto)
    {
        if (dto.EndTime <= dto.StartTime)
        {
            throw new InvalidOperationException("End time must be after start time");
        }

        var db = _dbContextAccessor.GetDbContext();

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new InvalidOperationException("Selected branch was not found");
            }
        }

        var shift = new Shift
        {
            Name      = dto.Name,
            StartTime = dto.StartTime,
            EndTime   = dto.EndTime,
            BranchId  = dto.BranchId,
            IsActive  = dto.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Set<Shift>().Add(shift);
        await db.SaveChangesAsync();

        _logger.LogInformation("Shift created: {Name}", shift.Name);

        return await GetByIdAsync(shift.Id) ?? _mapper.Map<ShiftDto>(shift);
    }

    public async Task<ShiftDto> UpdateAsync(int id, CreateShiftDto dto)
    {
        if (dto.EndTime <= dto.StartTime)
        {
            throw new InvalidOperationException("End time must be after start time");
        }

        var db = _dbContextAccessor.GetDbContext();
        var shift = await db.Set<Shift>().FirstOrDefaultAsync(s => s.Id == id);
        if (shift == null)
        {
            throw new KeyNotFoundException($"Shift with ID {id} not found");
        }

        shift.Name      = dto.Name;
        shift.StartTime = dto.StartTime;
        shift.EndTime   = dto.EndTime;
        shift.BranchId  = dto.BranchId;
        shift.IsActive  = dto.IsActive;
        shift.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        _logger.LogInformation("Shift updated: {Id}", id);

        return await GetByIdAsync(id) ?? _mapper.Map<ShiftDto>(shift);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var shift = await db.Set<Shift>().FirstOrDefaultAsync(s => s.Id == id);
        if (shift == null)
        {
            throw new KeyNotFoundException($"Shift with ID {id} not found");
        }

        var hasAssignments = await db.Set<ShiftAssignment>().AnyAsync(a => a.ShiftId == id);
        if (hasAssignments)
        {
            throw new InvalidOperationException("Cannot delete a shift that has existing assignments");
        }

        db.Set<Shift>().Remove(shift);
        await db.SaveChangesAsync();

        _logger.LogInformation("Shift deleted: {Id}", id);
        return true;
    }

    // ────────────────────────────────────────────────────────────────────
    // Shift assignments
    // ────────────────────────────────────────────────────────────────────

    public async Task<ShiftAssignmentDto> AssignAsync(CreateShiftAssignmentDto dto)
    {
        var db = _dbContextAccessor.GetDbContext();

        var employee = await db.Set<EmployeeProfile>()
            .FirstOrDefaultAsync(e => e.Id == dto.EmployeeProfileId && e.IsDeleted == false);
        if (employee == null)
        {
            throw new InvalidOperationException("Selected employee was not found");
        }

        var shift = await db.Set<Shift>().FirstOrDefaultAsync(s => s.Id == dto.ShiftId);
        if (shift == null)
        {
            throw new InvalidOperationException("Selected shift was not found");
        }

        var dateOnly = dto.Date.Date;

        var existing = await db.Set<ShiftAssignment>()
            .FirstOrDefaultAsync(a => a.EmployeeProfileId == dto.EmployeeProfileId && a.Date == dateOnly);

        if (existing != null)
        {
            // One assignment per employee per day — update the existing row rather than throwing,
            // so re-assigning an employee to a different shift on the same day is a simple upsert.
            existing.ShiftId = dto.ShiftId;
            await db.SaveChangesAsync();

            _logger.LogInformation("Shift assignment updated for employee {EmployeeProfileId} on {Date}", dto.EmployeeProfileId, dateOnly);
            return await LoadAssignmentDtoAsync(existing.Id);
        }

        var assignment = new ShiftAssignment
        {
            EmployeeProfileId = dto.EmployeeProfileId,
            ShiftId           = dto.ShiftId,
            Date              = dateOnly,
            CreatedAt         = DateTime.UtcNow
        };

        db.Set<ShiftAssignment>().Add(assignment);
        await db.SaveChangesAsync();

        _logger.LogInformation("Employee {EmployeeProfileId} assigned to shift {ShiftId} on {Date}", dto.EmployeeProfileId, dto.ShiftId, dateOnly);

        return await LoadAssignmentDtoAsync(assignment.Id);
    }

    public async Task<List<ShiftAssignmentDto>> GetAssignmentsAsync(ShiftAssignmentFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query = db.Set<ShiftAssignment>()
            .Include(a => a.EmployeeProfile).ThenInclude(e => e.User)
            .Include(a => a.Shift)
            .AsQueryable();

        if (filter.EmployeeProfileId.HasValue)
        {
            query = query.Where(a => a.EmployeeProfileId == filter.EmployeeProfileId.Value);
        }

        if (filter.ShiftId.HasValue)
        {
            query = query.Where(a => a.ShiftId == filter.ShiftId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(a => a.Date >= filter.StartDate.Value.Date);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(a => a.Date <= filter.EndDate.Value.Date);
        }

        var assignments = await query.OrderByDescending(a => a.Date).ToListAsync();
        return _mapper.Map<List<ShiftAssignmentDto>>(assignments);
    }

    public async Task<bool> RemoveAssignmentAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var assignment = await db.Set<ShiftAssignment>().FirstOrDefaultAsync(a => a.Id == id);
        if (assignment == null)
        {
            throw new KeyNotFoundException($"Shift assignment with ID {id} not found");
        }

        db.Set<ShiftAssignment>().Remove(assignment);
        await db.SaveChangesAsync();

        _logger.LogInformation("Shift assignment removed: {Id}", id);
        return true;
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task<ShiftAssignmentDto> LoadAssignmentDtoAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var reloaded = await db.Set<ShiftAssignment>()
            .Include(a => a.EmployeeProfile).ThenInclude(e => e.User)
            .Include(a => a.Shift)
            .FirstAsync(a => a.Id == id);

        return _mapper.Map<ShiftAssignmentDto>(reloaded);
    }
}
