using System.Text.Json.Serialization;

namespace MiPos.Application.Catalog.Requests;

public class UpdateProductRequest : CreateProductRequest
{
    [JsonRequired]
    public bool IsActive { get; set; }
}
