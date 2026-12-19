namespace MiPos.Application.Catalog.Responses;

public class SellableCategoryResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<SellableProductResponse> Products { get; set; } = [];
}
