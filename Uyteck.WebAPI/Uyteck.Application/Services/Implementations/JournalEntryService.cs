using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.JournalEntry;
using Uyteck.Application.Extensions;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Simple append-only CRUD (no update/delete — journal entries are never edited once posted,
/// mirrors StockMovement's ledger style) + a trial balance aggregation. No dedicated repository — uses
/// IDbContextAccessor directly, mirroring TaxRuleService/PurchaseReturnService.</summary>
public class JournalEntryService : IJournalEntryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<JournalEntryService> _logger;

    public JournalEntryService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<JournalEntryService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    private IQueryable<JournalEntry> DetailsQuery() =>
        _dbContextAccessor.GetDbContext().Set<JournalEntry>().Include(j => j.CreatedByUser);

    public async Task<JournalEntryDto?> GetByIdAsync(int id)
    {
        var entry = await DetailsQuery().FirstOrDefaultAsync(j => j.Id == id);
        return entry == null ? null : _mapper.Map<JournalEntryDto>(entry);
    }

    public async Task<PagedResult<JournalEntryDto>> GetPagedAsync(JournalEntryFilterDto filter)
    {
        var query = DetailsQuery();

        if (filter.DateFrom.HasValue) query = query.Where(j => j.EntryDate >= filter.DateFrom.Value);
        if (filter.DateTo.HasValue)   query = query.Where(j => j.EntryDate <= filter.DateTo.Value);

        query = !string.IsNullOrWhiteSpace(filter.SortField)
            ? query.ApplyDynamicSort(filter.SortField, filter.SortOrder < 0)
            : query.OrderByDescending(j => j.EntryDate);

        var paged = await query.ToPagedResultAsync(filter.Page, filter.PageSize);

        return new PagedResult<JournalEntryDto>
        {
            Items = _mapper.Map<List<JournalEntryDto>>(paged.Items),
            TotalCount = paged.TotalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<JournalEntryDto> CreateAsync(CreateJournalEntryDto dto, int createdByUserId)
    {
        if (dto.Amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than zero");
        }

        if (string.Equals(dto.DebitAccountName.Trim(), dto.CreditAccountName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Debit and credit accounts must be different");
        }

        var entry = new JournalEntry
        {
            EntryDate         = dto.EntryDate,
            Description       = dto.Description,
            DebitAccountName  = dto.DebitAccountName.Trim(),
            CreditAccountName = dto.CreditAccountName.Trim(),
            Amount            = dto.Amount,
            ReferenceType     = dto.ReferenceType,
            ReferenceId       = dto.ReferenceId,
            CreatedByUserId   = createdByUserId,
            CreatedAt         = DateTime.UtcNow
        };

        var db = _dbContextAccessor.GetDbContext();
        db.Set<JournalEntry>().Add(entry);
        await db.SaveChangesAsync();

        _logger.LogInformation("Journal entry created: {Id} — {Debit}/{Credit} {Amount}",
            entry.Id, entry.DebitAccountName, entry.CreditAccountName, entry.Amount);

        var created = await DetailsQuery().FirstOrDefaultAsync(j => j.Id == entry.Id);
        return _mapper.Map<JournalEntryDto>(created);
    }

    public async Task<TrialBalanceDto> GetTrialBalanceAsync()
    {
        var db = _dbContextAccessor.GetDbContext();
        var entries = await db.Set<JournalEntry>().ToListAsync();

        var debitTotals = entries
            .GroupBy(e => e.DebitAccountName)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

        var creditTotals = entries
            .GroupBy(e => e.CreditAccountName)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

        var accountNames = debitTotals.Keys.Union(creditTotals.Keys).OrderBy(n => n).ToList();

        var rows = accountNames.Select(name => new TrialBalanceRowDto
        {
            AccountName = name,
            TotalDebit  = debitTotals.TryGetValue(name, out var d) ? d : 0,
            TotalCredit = creditTotals.TryGetValue(name, out var c) ? c : 0
        }).ToList();

        var grandTotalDebit  = rows.Sum(r => r.TotalDebit);
        var grandTotalCredit = rows.Sum(r => r.TotalCredit);

        return new TrialBalanceDto
        {
            Rows             = rows,
            GrandTotalDebit  = grandTotalDebit,
            GrandTotalCredit = grandTotalCredit,
            IsBalanced       = grandTotalDebit == grandTotalCredit
        };
    }
}
