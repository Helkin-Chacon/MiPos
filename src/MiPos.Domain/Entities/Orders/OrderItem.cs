namespace MiPos.Domain.Entities.Orders;

public class OrderItem
{
    public const string ActiveStatus = "ACTIVE";
    public const string CanceledStatus = "CANCELED";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public bool IsTakeaway { get; set; }
    public Guid UserId { get; set; }
    public string? AddedByName { get; set; }
    public string? AddedByRoleName { get; set; }
    public DateTime? AddedAt { get; set; }
    public int LineNumber { get; set; }
    public string? Barcode { get; set; }
    public required string ItemName { get; set; }
    public required string UnitOfMeasureCode { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineSubtotal { get; set; }
    public decimal LineTotal { get; set; }
    public string? Notes { get; set; }
    public string? ComboComponentsSnapshot { get; set; }
    public string Status { get; set; } = ActiveStatus;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
