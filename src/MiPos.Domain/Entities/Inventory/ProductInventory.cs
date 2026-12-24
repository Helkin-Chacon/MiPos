namespace MiPos.Domain.Entities.Inventory;

public class ProductInventory
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? BranchId { get; set; }
    public bool TracksInventory { get; set; }
    public decimal CurrentQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal? MinimumQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
