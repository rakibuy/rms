using System.Text.Json;
using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class AuditLogService : IAuditLogService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<AuditLogService> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AuditLogService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<AuditLogService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task LogAsync(
        int? userId,
        string action,
        string tableName,
        int? recordId    = null,
        object? oldValues = null,
        object? newValues = null,
        string? ipAddress = null)
    {
        try
        {
            var entry = new AuditLog
            {
                UserId    = userId,
                Action    = action.Length > 50 ? action[..50] : action,
                TableName = tableName.Length > 50 ? tableName[..50] : tableName,
                RecordId  = recordId,
                OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues, _jsonOptions) : null,
                NewValues = newValues != null ? JsonSerializer.Serialize(newValues, _jsonOptions) : null,
                IpAddress = ipAddress?.Length > 50 ? ipAddress[..50] : ipAddress,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<AuditLog>().AddAsync(entry);
            await _unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Audit logging must never crash the caller
            _logger.LogError(ex, "AuditLog write failed. Action={Action}, Table={Table}, User={UserId}",
                action, tableName, userId);
        }
    }

    public async Task<PagedResult<AuditLogDto>> GetLogsAsync(AuditLogFilterDto filter)
    {
        // Join with User to get username — use IQueryable projection so no memory bloat
        var db = _unitOfWork.Repository<AuditLog>().Query()
                    .Include(l => l.User);

        var query = db.AsQueryable();

        if (filter.UserId.HasValue)
            query = query.Where(l => l.UserId == filter.UserId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.ToLower();
            query = query.Where(l =>
                l.Action.ToLower().Contains(s) ||
                l.TableName.ToLower().Contains(s) ||
                (l.User != null && l.User.Username.ToLower().Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Action))
            query = query.Where(l => l.Action.ToLower().Contains(filter.Action.ToLower()));

        if (!string.IsNullOrWhiteSpace(filter.TableName))
            query = query.Where(l => l.TableName.ToLower().Contains(filter.TableName.ToLower()));

        if (filter.FromDate.HasValue)
            query = query.Where(l => l.CreatedAt >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(l => l.CreatedAt <= filter.ToDate.Value.AddDays(1));

        query = query.OrderByDescending(l => l.CreatedAt);

        var paged = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<AuditLogDto>
        {
            Items = paged.Items.Select(l => new AuditLogDto
            {
                Id        = l.Id,
                UserId    = l.UserId,
                UserName  = l.User?.Username,
                Action    = l.Action,
                TableName = l.TableName,
                RecordId  = l.RecordId,
                OldValues = l.OldValues,
                NewValues = l.NewValues,
                IpAddress = l.IpAddress,
                CreatedAt = l.CreatedAt
            }).ToList(),
            TotalCount = paged.TotalCount,
            PageNumber = paged.PageNumber,
            PageSize   = paged.PageSize
        };
    }
}
