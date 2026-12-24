namespace MiPos.Application.Orders.Responses;

public class OrderCategorySummaryResponse
{
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}
