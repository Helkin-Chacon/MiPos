namespace MiPos.Domain.Entities.Catalog;

public class Product
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public string? Barcode { get; set; }
    public Guid? CategoryId { get; set; }
    public int ProductTypeId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    public int UnitOfMeasureId { get; set; }
    public decimal? Price { get; set; }
    public bool TracksInventory { get; set; }
    public bool IsSellable { get; set; } = true;
    public string? TaxCode { get; set; }
    public decimal? TaxRate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long Version { get; set; } = 1;
}
