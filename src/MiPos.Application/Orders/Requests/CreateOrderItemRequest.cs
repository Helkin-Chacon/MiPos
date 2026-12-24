using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Orders.Requests;

public class CreateOrderItemRequest
{
    public Guid ProductId { get; set; }

    [Range(typeof(decimal), "0.0001", "99999999999999.9999", ParseLimitsInInvariantCulture = true)]
    public decimal Quantity { get; set; }

    public string? Notes { get; set; }
    public bool IsTakeaway { get; set; }
}
