namespace MiPos.Application.Catalog.Responses;

public class ProductResponse
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? CategoryId { get; set; }
    public int ProductTypeId { get; set; }
    public int UnitOfMeasureId { get; set; }
    public string? Barcode { get; set; }
    public bool HasImage { get; set; }
    public bool IsSellable { get; set; }
    public bool IsActive { get; set; }
    public decimal? Price { get; set; }
    public bool TracksInventory { get; set; }
    public decimal? InventoryQuantity { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
