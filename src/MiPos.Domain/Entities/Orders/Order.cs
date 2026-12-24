namespace MiPos.Domain.Entities.Orders;

public class Order
{
    public const string OpenStatus = "OPEN";
    public const string ClosedStatus = "CLOSED";
    public const string CanceledStatus = "CANCELED";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? RestaurantTableId { get; set; }
    public int OrderTypeId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public long Number { get; set; }
    public string Status { get; set; } = OpenStatus;
    public required string CurrencyCode { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
    public List<OrderItem> Items { get; set; } = [];
}
