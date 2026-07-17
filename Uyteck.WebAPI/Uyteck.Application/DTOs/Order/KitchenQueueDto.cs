namespace Uyteck.Application.DTOs.Order;

/// <summary>One ticket on the KDS board — a single order item with enough order context to display/act on it.</summary>
public class KitchenTicketDto
{
    public int      OrderItemId           { get; set; }
    public int      OrderId               { get; set; }
    public string   OrderNumber           { get; set; } = null!;
    public string   OrderType             { get; set; } = null!;
    public string   OrderStatus           { get; set; } = null!;
    public string?  TableNumber           { get; set; }
    public string   MenuItemNameSnapshot  { get; set; } = null!;
    public string?  MenuItemVariantName   { get; set; }
    public int      Quantity              { get; set; }
    public string?  Notes                 { get; set; }
    public string   KitchenStatus         { get; set; } = null!;
    public string   Priority              { get; set; } = null!;
    public int?     PreparationTimeMinutes{ get; set; }
    public DateTime? CreatedAt            { get; set; }

    public List<string> Addons { get; set; } = new();
}

/// <summary>Kanban-shaped: New / Accepted / Cooking / Ready columns.</summary>
public class KitchenQueueDto
{
    public List<KitchenTicketDto> New      { get; set; } = new();
    public List<KitchenTicketDto> Accepted { get; set; } = new();
    public List<KitchenTicketDto> Cooking  { get; set; } = new();
    public List<KitchenTicketDto> Ready    { get; set; } = new();
}
