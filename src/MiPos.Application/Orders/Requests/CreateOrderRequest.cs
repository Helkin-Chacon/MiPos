using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Orders.Requests;

public class CreateOrderRequest
{
    public Guid? TableId { get; set; }
    public int? OrderTypeId { get; set; }

    [Required, MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; set; } = [];
}
