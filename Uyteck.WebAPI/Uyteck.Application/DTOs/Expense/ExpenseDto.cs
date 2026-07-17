namespace Uyteck.Application.DTOs.Expense;

public class ExpenseDto
{
    public int       Id                  { get; set; }
    public int       ExpenseCategoryId   { get; set; }
    public string?   ExpenseCategoryName { get; set; }
    public int       BranchId            { get; set; }
    public string?   BranchName          { get; set; }
    public decimal   Amount              { get; set; }
    public string?   Description         { get; set; }
    public DateTime  ExpenseDate         { get; set; }
    public string    Status              { get; set; } = null!;
    public int?      ApprovedByUserId    { get; set; }
    public string?   ApprovedByName      { get; set; }
    public DateTime? ApprovedAt          { get; set; }
    public bool      IsRecurring         { get; set; }
    public string?   RecurrenceFrequency { get; set; }
    public DateTime? NextRecurrenceDate  { get; set; }
    public int       CreatedByUserId     { get; set; }
    public string?   CreatedByName       { get; set; }
    public DateTime? CreatedAt           { get; set; }
    public DateTime? UpdatedAt           { get; set; }
}

public class CreateExpenseDto
{
    public int       ExpenseCategoryId   { get; set; }
    public int       BranchId            { get; set; }
    public decimal   Amount              { get; set; }
    public string?   Description         { get; set; }
    public DateTime  ExpenseDate         { get; set; }
    public bool      IsRecurring         { get; set; } = false;
    public string?   RecurrenceFrequency { get; set; }
}

public class UpdateExpenseDto
{
    public int       ExpenseCategoryId   { get; set; }
    public int       BranchId            { get; set; }
    public decimal   Amount              { get; set; }
    public string?   Description         { get; set; }
    public DateTime  ExpenseDate         { get; set; }
    public bool      IsRecurring         { get; set; } = false;
    public string?   RecurrenceFrequency { get; set; }
}

public class ExpenseFilterDto
{
    public int?    BranchId          { get; set; }
    public int?    ExpenseCategoryId { get; set; }
    public string? Status            { get; set; }
    public DateTime? DateFrom        { get; set; }
    public DateTime? DateTo          { get; set; }
    public string? SortField         { get; set; }
    public int     SortOrder         { get; set; } = -1;
    public int     Page              { get; set; } = 1;
    public int     PageSize          { get; set; } = 10;
}
