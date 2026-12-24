using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Orders.Requests;

public class EditOrderItemRequest
{
    [Range(typeof(decimal), "0.0001", "99999999999999.9999", ParseLimitsInInvariantCulture = true)]
    public decimal? Quantity { get; set; }

    public bool? IsTakeaway { get; set; }
}
