namespace MiPos.Application.Catalog.Responses;

public class ComboResponse
{
    public ProductResponse Product { get; set; } = new();
    public List<ComboComponentResponse> Components { get; set; } = [];
}
