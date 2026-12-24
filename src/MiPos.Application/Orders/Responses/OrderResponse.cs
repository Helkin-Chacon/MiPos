namespace MiPos.Application.Orders.Responses;

public class OrderResponse
{
    public Guid Id { get; set; }
    public Guid? TableId { get; set; }
    public long Number { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
    public long Version { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public int OrderTypeId { get; set; }
    public decimal ProductsSubtotal { get; set; }
    public decimal PackagingCharge { get; set; }
    public decimal Total { get; set; }
    public List<OrderCategorySummaryResponse> CategorySummary { get; set; } = [];
    public List<OrderItemResponse> Items { get; set; } = [];
}
