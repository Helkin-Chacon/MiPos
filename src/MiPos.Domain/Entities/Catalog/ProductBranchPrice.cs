namespace MiPos.Domain.Entities.Catalog;

public class ProductBranchPrice
{
    public Guid BusinessId { get; set; }
    public Guid ProductId { get; set; }
    public Guid BranchId { get; set; }
    public decimal Price { get; set; }
}
