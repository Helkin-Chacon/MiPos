namespace MiPos.Domain.Entities.Catalog;

public class ComboComponent
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid ComboId { get; set; }
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
