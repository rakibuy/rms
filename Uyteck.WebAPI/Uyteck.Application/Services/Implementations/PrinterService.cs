using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Printer;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>No dedicated repository — Printer is a simple config table with no bespoke queries beyond
/// what IDbContextAccessor + the generic IUnitOfWork.Repository&lt;T&gt;() already provide, mirroring the
/// PurchaseReturnService pattern.</summary>
public class PrinterService : IPrinterService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<PrinterService> _logger;

    private static readonly string[] ValidPrinterTypes = Enum.GetNames(typeof(PrinterType));

    public PrinterService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<PrinterService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    private IQueryable<Printer> DetailsQuery(Microsoft.EntityFrameworkCore.DbContext db) =>
        db.Set<Printer>().Include(p => p.Branch);

    public async Task<PrinterDto?> GetByIdAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var entity = await DetailsQuery(db).FirstOrDefaultAsync(p => p.Id == id);
        return entity == null ? null : _mapper.Map<PrinterDto>(entity);
    }

    public async Task<PagedResult<PrinterDto>> GetPagedAsync(PrinterFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();
        var query = DetailsQuery(db).AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(s));
        }

        if (filter.BranchId.HasValue)
        {
            query = query.Where(p => p.BranchId == filter.BranchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.PrinterType))
        {
            query = query.Where(p => p.PrinterType == filter.PrinterType);
        }

        query = !string.IsNullOrWhiteSpace(filter.SortField)
            ? query.ApplyDynamicSort(filter.SortField, filter.SortOrder < 0)
            : query.OrderBy(p => p.Name);

        var totalCount = await query.CountAsync();
        var items = await query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync();

        return new PagedResult<PrinterDto>
        {
            Items = _mapper.Map<List<PrinterDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<PrinterDto> CreateAsync(CreatePrinterDto dto)
    {
        ValidateType(dto.PrinterType);

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        var db = _dbContextAccessor.GetDbContext();

        var printer = new Printer
        {
            Name           = dto.Name,
            PrinterType    = dto.PrinterType,
            ConnectionInfo = dto.ConnectionInfo,
            BranchId       = dto.BranchId,
            IsDefault      = false, // set below via the same unset-others-then-set logic as SetDefaultAsync
            IsActive       = dto.IsActive,
            CreatedAt      = DateTime.UtcNow,
            UpdatedAt      = DateTime.UtcNow,
            IsDeleted      = false
        };

        db.Set<Printer>().Add(printer);
        await db.SaveChangesAsync(); // flush to get printer.Id

        if (dto.IsDefault)
        {
            await SetDefaultInternalAsync(db, printer);
        }

        _logger.LogInformation("Printer created: {Name} ({PrinterType}) at branch {BranchId}", printer.Name, printer.PrinterType, printer.BranchId);

        return await LoadDtoAsync(printer.Id);
    }

    public async Task<PrinterDto> UpdateAsync(int id, CreatePrinterDto dto)
    {
        ValidateType(dto.PrinterType);

        var db = _dbContextAccessor.GetDbContext();
        var printer = await db.Set<Printer>().FirstOrDefaultAsync(p => p.Id == id);
        if (printer == null)
        {
            throw new KeyNotFoundException($"Printer with ID {id} not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        printer.Name           = dto.Name;
        printer.PrinterType    = dto.PrinterType;
        printer.ConnectionInfo = dto.ConnectionInfo;
        printer.BranchId       = dto.BranchId;
        printer.IsActive       = dto.IsActive;
        printer.UpdatedAt      = DateTime.UtcNow;

        await db.SaveChangesAsync();

        if (dto.IsDefault && !printer.IsDefault)
        {
            await SetDefaultInternalAsync(db, printer);
        }
        else if (!dto.IsDefault && printer.IsDefault)
        {
            printer.IsDefault = false;
            printer.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        _logger.LogInformation("Printer updated: {Id}", id);

        return await LoadDtoAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var printer = await db.Set<Printer>().FirstOrDefaultAsync(p => p.Id == id);
        if (printer == null) return false;

        printer.IsDeleted = true;
        printer.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Printer deleted: {Id}", id);

        return true;
    }

    public async Task<PrinterDto> SetDefaultAsync(int printerId)
    {
        var db = _dbContextAccessor.GetDbContext();
        var printer = await db.Set<Printer>().FirstOrDefaultAsync(p => p.Id == printerId);
        if (printer == null)
        {
            throw new KeyNotFoundException($"Printer with ID {printerId} not found");
        }

        await SetDefaultInternalAsync(db, printer);

        _logger.LogInformation("Printer {Id} set as default for branch {BranchId}, type {PrinterType}", printerId, printer.BranchId, printer.PrinterType);

        return await LoadDtoAsync(printerId);
    }

    public async Task<Printer?> GetDefaultForBranchAndTypeAsync(int branchId, string printerType)
    {
        var db = _dbContextAccessor.GetDbContext();
        return await db.Set<Printer>()
            .FirstOrDefaultAsync(p => p.BranchId == branchId && p.PrinterType == printerType && p.IsDefault && p.IsActive);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    /// <summary>Unsets any other default printer for the same (BranchId, PrinterType) combo, then sets
    /// this one — the single source of truth for "only one default per branch+type", enforced here since
    /// there's no DB constraint for it.</summary>
    private static async Task SetDefaultInternalAsync(Microsoft.EntityFrameworkCore.DbContext db, Printer printer)
    {
        var others = await db.Set<Printer>()
            .Where(p => p.BranchId == printer.BranchId && p.PrinterType == printer.PrinterType && p.Id != printer.Id && p.IsDefault)
            .ToListAsync();

        foreach (var other in others)
        {
            other.IsDefault = false;
            other.UpdatedAt = DateTime.UtcNow;
        }

        printer.IsDefault = true;
        printer.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
    }

    private static void ValidateType(string printerType)
    {
        if (!ValidPrinterTypes.Contains(printerType))
        {
            throw new InvalidOperationException($"Printer type must be one of: {string.Join(", ", ValidPrinterTypes)}");
        }
    }

    private async Task<PrinterDto> LoadDtoAsync(int id)
    {
        var db = _dbContextAccessor.GetDbContext();
        var reloaded = await DetailsQuery(db).FirstOrDefaultAsync(p => p.Id == id);
        return _mapper.Map<PrinterDto>(reloaded!);
    }
}
