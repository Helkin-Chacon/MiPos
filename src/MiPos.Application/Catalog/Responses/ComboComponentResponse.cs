namespace MiPos.Application.Catalog.Responses;

public class ComboComponentResponse
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}
