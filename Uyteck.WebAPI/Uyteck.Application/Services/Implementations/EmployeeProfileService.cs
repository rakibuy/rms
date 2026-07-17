using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.EmployeeProfile;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class EmployeeProfileService : IEmployeeProfileService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<EmployeeProfileService> _logger;

    public EmployeeProfileService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<EmployeeProfileService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<EmployeeProfileDto?> GetByIdAsync(int id)
    {
        var profile = await _unitOfWork.EmployeeProfiles.GetByIdWithDetailsAsync(id);
        return profile == null ? null : _mapper.Map<EmployeeProfileDto>(profile);
    }

    public async Task<PagedResult<EmployeeProfileDto>> GetPagedAsync(EmployeeProfileFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.EmployeeProfiles.GetPagedAsync(
            filter.Search, filter.BranchId, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<EmployeeProfileDto>
        {
            Items = _mapper.Map<List<EmployeeProfileDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<EmployeeProfileDto> CreateAsync(CreateEmployeeProfileDto dto)
    {
        var db = _dbContextAccessor.GetDbContext();

        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == dto.UserId && u.IsDeleted != true);
        if (user == null)
        {
            throw new InvalidOperationException("Selected user was not found");
        }

        var existingProfile = await _unitOfWork.EmployeeProfiles.GetByUserIdAsync(dto.UserId);
        if (existingProfile != null)
        {
            throw new InvalidOperationException("This user already has an employee profile");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        var profile = new EmployeeProfile
        {
            UserId                = dto.UserId,
            EmployeeCode          = await GenerateEmployeeCodeAsync(),
            JoiningDate           = dto.JoiningDate,
            Designation           = dto.Designation,
            BasicSalary           = dto.BasicSalary,
            HourlyRate            = dto.HourlyRate,
            BranchId              = dto.BranchId,
            EmergencyContactName  = dto.EmergencyContactName,
            EmergencyContactPhone = dto.EmergencyContactPhone,
            IsActive              = dto.IsActive,
            CreatedAt             = DateTime.UtcNow,
            UpdatedAt             = DateTime.UtcNow,
            IsDeleted             = false
        };

        await _unitOfWork.EmployeeProfiles.AddAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Employee profile created: {Code}", profile.EmployeeCode);

        var created = await _unitOfWork.EmployeeProfiles.GetByIdWithDetailsAsync(profile.Id);
        return _mapper.Map<EmployeeProfileDto>(created);
    }

    public async Task<EmployeeProfileDto> UpdateAsync(int id, UpdateEmployeeProfileDto dto)
    {
        var profile = await _unitOfWork.EmployeeProfiles.GetByIdAsync(id);
        if (profile == null)
        {
            throw new KeyNotFoundException($"Employee profile with ID {id} not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        profile.JoiningDate           = dto.JoiningDate;
        profile.Designation           = dto.Designation;
        profile.BasicSalary           = dto.BasicSalary;
        profile.HourlyRate            = dto.HourlyRate;
        profile.BranchId              = dto.BranchId;
        profile.EmergencyContactName  = dto.EmergencyContactName;
        profile.EmergencyContactPhone = dto.EmergencyContactPhone;
        profile.IsActive              = dto.IsActive;
        profile.UpdatedAt             = DateTime.UtcNow;

        await _unitOfWork.EmployeeProfiles.UpdateAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Employee profile updated: {Id}", id);

        var updated = await _unitOfWork.EmployeeProfiles.GetByIdWithDetailsAsync(id);
        return _mapper.Map<EmployeeProfileDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var profile = await _unitOfWork.EmployeeProfiles.GetByIdAsync(id);
        if (profile == null)
        {
            throw new KeyNotFoundException($"Employee profile with ID {id} not found");
        }

        profile.IsDeleted = true;
        profile.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.EmployeeProfiles.UpdateAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Employee profile deleted: {Id}", id);
        return true;
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task<string> GenerateEmployeeCodeAsync()
    {
        var seq = await _unitOfWork.EmployeeProfiles.GetNextEmployeeSequenceAsync();
        return $"EMP-{seq:D4}";
    }
}
