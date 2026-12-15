namespace MiPos.Application.Catalog.Requests;

public class CreateComboComponentRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
}
