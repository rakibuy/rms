namespace Uyteck.Application.DTOs.Recipe;

public class RecipeDto
{
    public int      Id                     { get; set; }
    public int      MenuItemId             { get; set; }
    public string?  MenuItemName           { get; set; }
    public decimal  MenuItemPrice          { get; set; }
    public int?     PreparationTimeMinutes { get; set; }
    public string?  Instructions           { get; set; }
    public bool     IsActive               { get; set; }
    public List<RecipeIngredientDto> Ingredients { get; set; } = new();
    public DateTime? CreatedAt             { get; set; }
    public DateTime? UpdatedAt             { get; set; }
}

public class RecipeIngredientDto
{
    public int     Id              { get; set; }
    public int     RawMaterialId   { get; set; }
    public string? RawMaterialName { get; set; }
    public string? Unit            { get; set; }
    public decimal Quantity        { get; set; }
    public decimal CostPerUnit     { get; set; }
    public decimal LineCost        => Quantity * CostPerUnit;
}

public class RecipeIngredientInputDto
{
    public int     RawMaterialId { get; set; }
    public decimal Quantity      { get; set; }
}

public class CreateRecipeDto
{
    public int      MenuItemId             { get; set; }
    public int?     PreparationTimeMinutes { get; set; }
    public string?  Instructions           { get; set; }
    public bool     IsActive               { get; set; } = true;
    public List<RecipeIngredientInputDto> Ingredients { get; set; } = new();
}

public class RecipeFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class FoodCostDto
{
    public int     MenuItemId    { get; set; }
    public string  MenuItemName  { get; set; } = null!;
    public decimal MenuItemPrice { get; set; }
    public decimal FoodCost      { get; set; }
    public decimal Margin        => MenuItemPrice - FoodCost;
    public decimal MarginPercent => MenuItemPrice > 0 ? Math.Round(Margin / MenuItemPrice * 100m, 2) : 0;
}
