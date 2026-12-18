namespace MiPos.Domain.Entities.Inventory;

public class InventoryMovement
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid ProductInventoryId { get; set; }
    public Guid BranchId { get; set; }
    public Guid UserId { get; set; }
    public int MovementTypeId { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal PreviousQuantity { get; set; }
    public decimal ResultingQuantity { get; set; }
    public DateTime OperationAt { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
