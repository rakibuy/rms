namespace Uyteck.Application.DTOs.ExpenseCategory;

public class ExpenseCategoryDto
{
    public int       Id          { get; set; }
    public string    Name        { get; set; } = null!;
    public string?   Description { get; set; }
    public bool      IsActive    { get; set; }
    public DateTime? CreatedAt   { get; set; }
    public DateTime? UpdatedAt   { get; set; }
}

public class CreateExpenseCategoryDto
{
    public string  Name        { get; set; } = null!;
    public string? Description { get; set; }
    public bool    IsActive    { get; set; } = true;
}
