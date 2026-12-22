using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Catalog.Requests;

public class CreateProductRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
    public string? ImageBase64 { get; set; }
    public Guid? CategoryId { get; set; }
    public int? ProductTypeId { get; set; }
    public int UnitOfMeasureId { get; set; }

    [StringLength(100)]
    public string? Barcode { get; set; }

    public bool IsSellable { get; set; } = true;
    public decimal? Price { get; set; }
    public bool? TracksInventory { get; set; }
    public decimal? InventoryQuantity { get; set; }
}
