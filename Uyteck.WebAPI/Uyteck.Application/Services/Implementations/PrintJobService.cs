using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PrintJob;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Creates audit/queue records for print-trigger points (kitchen ticket on send-to-kitchen,
/// receipt on checkout). IMPORTANT — there is no physical printer hardware anywhere in this build: no
/// ESC/POS, no network/Bluetooth transmission. "Status = SENT" here means only "successfully queued and
/// logged" — see the PrintJobStatus enum doc comment. This gives an admin visibility into what "would
/// have" printed and lets them configure routing, without pretending hardware integration exists.</summary>
public class PrintJobService : IPrintJobService
{
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IPrinterService _printerService;
    private readonly IMapper _mapper;
    private readonly ILogger<PrintJobService> _logger;

    public PrintJobService(
        IDbContextAccessor dbContextAccessor,
        IPrinterService printerService,
        IMapper mapper,
        ILogger<PrintJobService> logger)
    {
        _dbContextAccessor = dbContextAccessor;
        _printerService = printerService;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<PrintJob> CreateJobAsync(string documentType, string referenceType, int referenceId, int branchId)
    {
        // Document-type → printer-type routing: KITCHEN_TICKET goes to a KITCHEN printer; RECEIPT prefers
        // an INVOICE printer but falls back to THERMAL (many small restaurants only have one thermal
        // printer at the counter handling both receipts and — less commonly — tickets).
        var candidateTypes = documentType == PrintDocumentType.KITCHEN_TICKET.ToString()
            ? new[] { PrinterType.KITCHEN.ToString() }
            : new[] { PrinterType.INVOICE.ToString(), PrinterType.THERMAL.ToString() };

        Printer? printer = null;
        foreach (var type in candidateTypes)
        {
            printer = await _printerService.GetDefaultForBranchAndTypeAsync(branchId, type);
            if (printer != null) break;
        }

        var db = _dbContextAccessor.GetDbContext();

        var job = new PrintJob
        {
            PrinterId     = printer?.Id, // null = unrouted (no printer configured for this branch/type yet)
            DocumentType  = documentType,
            ReferenceType = referenceType,
            ReferenceId   = referenceId,
            // Flipped straight to SENT — there's no real transmission step to await, so QUEUED would never
            // be a meaningfully different, observable state in this build. Documented in PrintJobStatus.
            Status        = PrintJobStatus.SENT.ToString(),
            CreatedAt     = DateTime.UtcNow
        };

        db.Set<PrintJob>().Add(job);
        await db.SaveChangesAsync();

        if (printer == null)
        {
            _logger.LogInformation(
                "Print job created UNROUTED (no default {DocumentType} printer configured for branch {BranchId}) — {ReferenceType} #{ReferenceId}",
                documentType, branchId, referenceType, referenceId);
        }
        else
        {
            _logger.LogInformation(
                "Print job created for {ReferenceType} #{ReferenceId} → printer '{PrinterName}' ({DocumentType})",
                referenceType, referenceId, printer.Name, documentType);
        }

        return job;
    }

    public async Task<PagedResult<PrintJobDto>> GetHistoryAsync(PrintJobFilterDto filter)
    {
        var db = _dbContextAccessor.GetDbContext();

        var query = db.Set<PrintJob>()
            .Include(j => j.Printer)
            .AsQueryable();

        if (filter.BranchId.HasValue)
        {
            query = query.Where(j => j.Printer != null && j.Printer.BranchId == filter.BranchId.Value);
        }

        if (filter.DateFrom.HasValue)
        {
            query = query.Where(j => j.CreatedAt >= filter.DateFrom.Value);
        }

        if (filter.DateTo.HasValue)
        {
            query = query.Where(j => j.CreatedAt <= filter.DateTo.Value);
        }

        query = filter.SortOrder < 0
            ? query.OrderByDescending(j => j.CreatedAt)
            : query.OrderBy(j => j.CreatedAt);

        var totalCount = await query.CountAsync();
        var items = await query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync();

        return new PagedResult<PrintJobDto>
        {
            Items = _mapper.Map<List<PrintJobDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
