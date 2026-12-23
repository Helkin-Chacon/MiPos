namespace MiPos.Application.Catalog.Responses;

public class ProductImageResponse
{
    public Guid ProductId { get; set; }
    public string ImageBase64 { get; set; } = string.Empty;
}
