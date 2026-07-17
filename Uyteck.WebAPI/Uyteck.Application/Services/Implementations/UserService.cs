using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.User;
using Uyteck.Application.DTOs.Export;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class UserService : IUserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<UserService> _logger;
    private readonly IDbContextAccessor _dbAccessor;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;
    private readonly IPermissionCacheInvalidator _permissionCache;

    public UserService(
        IUnitOfWork          unitOfWork,
        IMapper              mapper,
        ILogger<UserService> logger,
        IDbContextAccessor   dbAccessor,
        INotificationService notificationService,
        IEmailService        emailService,
        IPermissionCacheInvalidator permissionCache)
    {
        _unitOfWork          = unitOfWork;
        _mapper              = mapper;
        _logger              = logger;
        _dbAccessor          = dbAccessor;
        _notificationService = notificationService;
        _emailService        = emailService;
        _permissionCache     = permissionCache;
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var user = await _unitOfWork.Users.GetUserWithRolesAsync(id);
        return user == null ? null : _mapper.Map<UserDto>(user);
    }

    public async Task<PagedResult<UserDto>> GetAllAsync(int pageNumber = 1, int pageSize = 10)
    {
        // DB-side: only fetches the requested page, never loads all rows
        var query = _unitOfWork.Users.QueryWithRoles().OrderBy(u => u.Id);
        var pagedResult = await query.ToPagedResultAsync(pageNumber, pageSize);

        return new PagedResult<UserDto>
        {
            Items      = _mapper.Map<List<UserDto>>(pagedResult.Items),
            TotalCount = pagedResult.TotalCount,
            PageNumber = pagedResult.PageNumber,
            PageSize   = pagedResult.PageSize
        };
    }

    public async Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter)
    {
        // Start from DB-side IQueryable — zero rows loaded yet
        var query = _unitOfWork.Users.QueryWithRoles();

        // ── Filters (translated to SQL WHERE) ──────────────────────────────────
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.ToLower();
            query = query.Where(u =>
                u.Username.ToLower().Contains(search) ||
                u.Email.ToLower().Contains(search) ||
                (u.FirstName != null && u.FirstName.ToLower().Contains(search)) ||
                (u.LastName  != null && u.LastName.ToLower().Contains(search)));
        }

        if (filter.Roles != null && filter.Roles.Any())
        {
            query = query.Where(u =>
                u.UserRoleUsers.Any(ur => filter.Roles.Contains(ur.Role.Name)));
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == filter.IsActive.Value);
        }

        // ── Sorting (translated to SQL ORDER BY) ───────────────────────────────
        var isDescending = filter.SortOrder == -1;
        query = query.ApplyDynamicSort(filter.SortField, isDescending);

        if (string.IsNullOrWhiteSpace(filter.SortField))
            query = query.OrderBy(u => u.Id); // stable default sort

        // ── Pagination (translated to SQL LIMIT / OFFSET) ──────────────────────
        var pagedResult = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<UserDto>
        {
            Items      = _mapper.Map<List<UserDto>>(pagedResult.Items),
            TotalCount = pagedResult.TotalCount,
            PageNumber = pagedResult.PageNumber,
            PageSize   = pagedResult.PageSize
        };
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto)
    {
        var existing = await _unitOfWork.Users.GetByUsernameOrEmailAsync(dto.Username);
        if (existing != null)
            throw new InvalidOperationException("Username or email already exists");

        var user = _mapper.Map<User>(dto);
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync(); // flush so user.Id is assigned by the DB

        var roleIdsToAssign = dto.RoleIds.Any() ? dto.RoleIds : null;

        if (roleIdsToAssign == null)
        {
            var defaultRole = await _unitOfWork.Roles.GetByNameAsync("User")
                           ?? await _unitOfWork.Roles.GetByNameAsync("user");
            if (defaultRole != null)
                roleIdsToAssign = new List<int> { defaultRole.Id };
        }

        if (roleIdsToAssign != null)
        {
            var db = _dbAccessor.GetDbContext();
            await db.Set<UserRole>().AddRangeAsync(
                roleIdsToAssign.Select(rid => new UserRole { UserId = user.Id, RoleId = rid }));
            await db.SaveChangesAsync();
        }

        _logger.LogInformation("User created: {Username}", user.Username);

        var created = await _unitOfWork.Users.GetUserWithRolesAsync(user.Id);

        // ── Notifications + Email ─────────────────────────────────────────────
        // Fire-and-forget: don't let notification failure block user creation
        _ = Task.Run(async () =>
        {
            try
            {
                // In-app: welcome notification to the new user
                await _notificationService.SendAsync(
                    userId    : user.Id,
                    title     : "Welcome to the platform!",
                    message   : $"Your account has been created successfully. Username: {user.Username}",
                    type      : "SUCCESS",
                    actionUrl : "/profile",
                    icon      : "pi pi-check-circle");

                // Email: account created with temporary password (if set)
                if (!string.IsNullOrEmpty(dto.Password) && !string.IsNullOrEmpty(user.Email))
                    await _emailService.SendAccountCreatedEmailAsync(user.Email, user.Username, dto.Password);
                else if (!string.IsNullOrEmpty(user.Email))
                    await _emailService.SendWelcomeEmailAsync(user.Email, user.Username);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Post-create notification/email failed for user {UserId}", user.Id);
            }
        });

        return _mapper.Map<UserDto>(created!);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserDto dto)
    {
        // GetByIdAsync (no Includes) — avoids loading UserRoles into the tracker,
        // which would conflict with the explicit delete/insert below.
        var user = await _unitOfWork.Users.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"User with ID {id} not found");

        var previousIsActive = user.IsActive;

        if (dto.Email     != null) user.Email     = dto.Email;
        if (dto.FirstName != null) user.FirstName = dto.FirstName;
        if (dto.LastName  != null) user.LastName  = dto.LastName;
        if (dto.IsActive.HasValue) user.IsActive  = dto.IsActive.Value;
        user.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // ── Notify on active status change ────────────────────────────────────
        if (dto.IsActive.HasValue && dto.IsActive.Value != previousIsActive)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    if (dto.IsActive.Value)
                    {
                        // Account reactivated
                        await _notificationService.SendAsync(
                            userId  : id,
                            title   : "Account Reactivated",
                            message : "Your account has been reactivated. You can now log in.",
                            type    : "SUCCESS",
                            icon    : "pi pi-check-circle");

                        if (!string.IsNullOrEmpty(user.Email))
                            await _emailService.SendAccountActivatedEmailAsync(user.Email, user.Username);
                    }
                    else
                    {
                        // Account deactivated
                        await _notificationService.SendAsync(
                            userId  : id,
                            title   : "Account Deactivated",
                            message : "Your account has been deactivated. Please contact your administrator.",
                            type    : "WARNING",
                            icon    : "pi pi-exclamation-triangle");

                        if (!string.IsNullOrEmpty(user.Email))
                            await _emailService.SendAccountDeactivatedEmailAsync(user.Email, user.Username);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Post-update notification/email failed for user {UserId}", id);
                }
            });
        }

        if (dto.RoleIds != null)
        {
            var db = _dbAccessor.GetDbContext();
            // ExecuteDeleteAsync bypasses the tracker → no ordering conflicts
            await db.Set<UserRole>().Where(ur => ur.UserId == id).ExecuteDeleteAsync();
            if (dto.RoleIds.Count > 0)
            {
                await db.Set<UserRole>().AddRangeAsync(
                    dto.RoleIds.Select(rid => new UserRole { UserId = id, RoleId = rid }));
                await db.SaveChangesAsync();
            }
        }

        _logger.LogInformation("User updated: {UserId}", id);

        var updated = await _unitOfWork.Users.GetUserWithRolesAsync(id);
        return _mapper.Map<UserDto>(updated!);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(id);
        if (user == null) return false;

        if (user.IsSystem)
            throw new InvalidOperationException("System users cannot be deleted.");

        user.IsDeleted = true;
        user.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("User deleted: {UserId}", id);

        return true;
    }

    public async Task<bool> AssignRolesAsync(int userId, List<int> roleIds)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) return false;

        var existingRoles = await _unitOfWork.Repository<UserRole>()
            .FindAsync(ur => ur.UserId == userId);

        foreach (var ur in existingRoles)
        {
            await _unitOfWork.Repository<UserRole>().DeleteAsync(ur);
        }

        foreach (var roleId in roleIds)
        {
            await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole
            {
                UserId = userId,
                RoleId = roleId
            });
        }

        await _unitOfWork.SaveChangesAsync();

        // Roles changed → drop this user's cached permissions so the next request is fresh
        _permissionCache.InvalidateUser(userId);

        _logger.LogInformation("Roles assigned to user: {UserId}", userId);

        // ── Notify user their roles changed ───────────────────────────────────
        _ = Task.Run(async () =>
        {
            try
            {
                // Get role names for the message
                var db        = _dbAccessor.GetDbContext();
                var roleNames = await db.Set<Role>()
                    .Where(r => roleIds.Contains(r.Id))
                    .Select(r => r.Name)
                    .ToListAsync();

                var rolesText = roleNames.Any()
                    ? string.Join(", ", roleNames)
                    : "no roles";

                await _notificationService.SendAsync(
                    userId  : userId,
                    title   : "Your Roles Have Been Updated",
                    message : $"Your roles have been updated to: {rolesText}",
                    type    : "INFO",
                    icon    : "pi pi-id-card");

                if (!string.IsNullOrEmpty(user.Email) && roleNames.Any())
                    await _emailService.SendRolesAssignedEmailAsync(user.Email, user.Username, roleNames);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Post-role-assign notification/email failed for user {UserId}", userId);
            }
        });

        return true;
    }

    public async Task<List<string>> GetUserPermissionsAsync(int userId)
    {
        var permissions = await _unitOfWork.Users.GetUserPermissionsAsync(userId);
        return permissions.ToList();
    }

    public async Task<bool> HasPermissionAsync(int userId, string permissionCode)
    {
        return await _unitOfWork.Users.HasPermissionAsync(userId, permissionCode);
    }

    public async Task<List<UserDto>> GetUsersForExportAsync(ExportRequest request, UserFilterDto? filter = null)
    {
        // DB-side IQueryable — no memory bloat even for large exports
        var query = _unitOfWork.Users.QueryWithRoles();

        switch (request.Scope)
        {
            case ExportScope.DateRange:
                if (request.FromDate.HasValue)
                    query = query.Where(u => u.CreatedAt >= request.FromDate.Value);
                if (request.ToDate.HasValue)
                    query = query.Where(u => u.CreatedAt < request.ToDate.Value.AddDays(1));
                break;

            case ExportScope.All:
            default:
                break;
        }

        // Apply search filter from optional UserFilterDto
        if (filter != null && !string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.ToLower();
            query = query.Where(u =>
                u.Username.ToLower().Contains(search) ||
                u.Email.ToLower().Contains(search));
        }

        if (filter?.IsActive.HasValue == true)
            query = query.Where(u => u.IsActive == filter.IsActive.Value);

        var users = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();
        return _mapper.Map<List<UserDto>>(users);
    }

    // ═══════════════════════════════════════════════════════════════════
    // GetMyProfileAsync — returns the full profile of the current user
    // ═══════════════════════════════════════════════════════════════════
    public async Task<UserProfileDto> GetMyProfileAsync(int userId)
    {
        var db = _dbAccessor.GetDbContext();

        // ── 1. User basic info ────────────────────────────────────────
        var user = await _unitOfWork.Users.GetUserWithRolesAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found");

        var profile = new UserProfileDto
        {
            Id                 = user.Id,
            Username           = user.Username,
            Email              = user.Email,
            FirstName          = user.FirstName,
            LastName           = user.LastName,
            FullName           = $"{user.FirstName} {user.LastName}".Trim(),
            AvatarUrl          = user.AvatarUrl,
            PhoneNumber        = user.PhoneNumber,
            Timezone           = user.Timezone,
            CountryCode        = user.CountryCode,
            LanguageCode       = user.LanguageCode,
            IsActive           = user.IsActive ?? true,
            IsGoogleUser       = !string.IsNullOrEmpty(user.GoogleId),
            IsEmailConfirmed   = user.IsEmailConfirmed,
            IsTwoFactorEnabled = user.IsTwoFactorEnabled,
            MustChangePassword = user.MustChangePassword,
            CreatedAt          = user.CreatedAt,
            LastLoginAt        = user.LastLoginAt,
            Roles              = user.UserRoleUsers.Select(ur => ur.Role.Name).ToList(),
        };

       

        return profile;
    }

    // ═══════════════════════════════════════════════════════════════════
    // UpdateMyProfileAsync — update editable fields of current user
    // ═══════════════════════════════════════════════════════════════════
    public async Task<UserDto> UpdateMyProfileAsync(int userId, UpdateMyProfileDto dto)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found");

        if (dto.FirstName    != null) user.FirstName    = dto.FirstName;
        if (dto.LastName     != null) user.LastName     = dto.LastName;
        if (dto.AvatarUrl    != null) user.AvatarUrl    = dto.AvatarUrl;
        if (dto.PhoneNumber  != null) user.PhoneNumber  = dto.PhoneNumber;
        if (dto.Timezone     != null) user.Timezone     = dto.Timezone;
        if (dto.CountryCode  != null) user.CountryCode  = dto.CountryCode;
        if (dto.LanguageCode != null) user.LanguageCode = dto.LanguageCode;
        user.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<User>().UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<UserDto>(user);
    }
}