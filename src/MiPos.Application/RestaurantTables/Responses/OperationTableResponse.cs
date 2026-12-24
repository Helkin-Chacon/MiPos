using MiPos.Application.Orders.Responses;

namespace MiPos.Application.RestaurantTables.Responses;

public class OperationTableResponse
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public OrderResponse? CurrentOrder { get; set; }
}
