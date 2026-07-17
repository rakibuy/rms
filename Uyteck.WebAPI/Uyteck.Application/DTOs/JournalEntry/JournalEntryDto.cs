namespace Uyteck.Application.DTOs.JournalEntry;

public class JournalEntryDto
{
    public int       Id                { get; set; }
    public DateTime  EntryDate         { get; set; }
    public string    Description       { get; set; } = null!;
    public string    DebitAccountName  { get; set; } = null!;
    public string    CreditAccountName { get; set; } = null!;
    public decimal   Amount            { get; set; }
    public string?   ReferenceType     { get; set; }
    public int?      ReferenceId       { get; set; }
    public int       CreatedByUserId   { get; set; }
    public string?   CreatedByName     { get; set; }
    public DateTime? CreatedAt         { get; set; }
}

public class CreateJournalEntryDto
{
    public DateTime EntryDate         { get; set; }
    public string   Description       { get; set; } = null!;
    public string   DebitAccountName  { get; set; } = null!;
    public string   CreditAccountName { get; set; } = null!;
    public decimal  Amount            { get; set; }
    public string?  ReferenceType     { get; set; }
    public int?     ReferenceId       { get; set; }
}

public class JournalEntryFilterDto
{
    public DateTime? DateFrom  { get; set; }
    public DateTime? DateTo    { get; set; }
    public string?   SortField { get; set; }
    public int       SortOrder { get; set; } = -1;
    public int       Page      { get; set; } = 1;
    public int       PageSize  { get; set; } = 10;
}

public class TrialBalanceRowDto
{
    public string  AccountName { get; set; } = null!;
    public decimal TotalDebit  { get; set; }
    public decimal TotalCredit { get; set; }
}

public class TrialBalanceDto
{
    public List<TrialBalanceRowDto> Rows             { get; set; } = new();
    public decimal                  GrandTotalDebit  { get; set; }
    public decimal                  GrandTotalCredit { get; set; }
    public bool                     IsBalanced       { get; set; }
}
