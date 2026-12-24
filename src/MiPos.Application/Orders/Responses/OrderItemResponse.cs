namespace MiPos.Application.Orders.Responses;

public class OrderItemResponse
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public bool IsTakeaway { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string UnitOfMeasureCode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public OrderItemAuthorResponse AddedBy { get; set; } = new();
    public DateTime? AddedAt { get; set; }
    public string? Notes { get; set; }
}
