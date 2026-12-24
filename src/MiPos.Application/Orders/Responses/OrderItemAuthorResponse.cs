namespace MiPos.Application.Orders.Responses;

public class OrderItemAuthorResponse
{
    public Guid UserId { get; set; }
    public string? Name { get; set; }
    public string? RoleName { get; set; }
}
