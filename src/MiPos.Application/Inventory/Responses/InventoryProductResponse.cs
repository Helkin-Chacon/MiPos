namespace MiPos.Application.Inventory.Responses;

public class InventoryProductResponse
{
    public Guid ProductId { get; set; }
    public Guid BranchId { get; set; }
    public required string Name { get; set; }
    public int UnitOfMeasureId { get; set; }
    public bool TracksInventory { get; set; }
    public decimal? CurrentQuantity { get; set; }
}
