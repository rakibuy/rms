using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.JournalEntry;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>Minimal manual journal for the small number of cases that don't come from Orders/Purchases
/// automatically (adjustments, owner drawings, etc.) — a simplified single-line-debit/single-line-credit
/// journal, NOT a full chart-of-accounts double-entry system.</summary>
public interface IJournalEntryService
{
    Task<JournalEntryDto?> GetByIdAsync(int id);
    Task<PagedResult<JournalEntryDto>> GetPagedAsync(JournalEntryFilterDto filter);
    Task<JournalEntryDto> CreateAsync(CreateJournalEntryDto dto, int createdByUserId);

    /// <summary>Groups all JournalEntry rows by account name (both debit and credit sides), summing amounts
    /// per account. Debit total should equal credit total in aggregate — that's the whole point of
    /// double-entry, even in this simplified single-line form.</summary>
    Task<TrialBalanceDto> GetTrialBalanceAsync();
}
