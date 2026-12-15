using System.Text.Json.Serialization;

namespace MiPos.Application.Catalog.Requests;

public class UpdateComboRequest : CreateComboRequest
{
    [JsonRequired]
    public bool IsActive { get; set; }
}
