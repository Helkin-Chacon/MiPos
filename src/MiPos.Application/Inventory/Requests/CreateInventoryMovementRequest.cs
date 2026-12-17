using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MiPos.Application.Inventory.Requests;

public class CreateInventoryMovementRequest
{
    [JsonRequired]
    public int MovementTypeId { get; set; }

    [JsonRequired]
    public decimal Quantity { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}
