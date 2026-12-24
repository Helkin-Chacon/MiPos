using System.Text.Json.Serialization;

namespace MiPos.Application.Orders.Requests;

public class SetOrderTakeawayRequest
{
    [JsonRequired]
    public bool IsTakeaway { get; set; }
}
