namespace MiPos.Application.Catalog.Responses;

public class SellableProductResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public decimal Price { get; set; }
    public bool HasImage { get; set; }
    public DateTime UpdatedAt { get; set; }
}
