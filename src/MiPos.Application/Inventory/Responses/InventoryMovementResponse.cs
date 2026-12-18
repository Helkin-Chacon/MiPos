namespace MiPos.Application.Inventory.Responses;

public class InventoryMovementResponse
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public Guid UserId { get; set; }
    public int MovementTypeId { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal PreviousQuantity { get; set; }
    public decimal ResultingQuantity { get; set; }
    public DateTime OperationAt { get; set; }
    public string? Reason { get; set; }
}
