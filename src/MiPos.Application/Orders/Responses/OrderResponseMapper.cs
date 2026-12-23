using MiPos.Domain.Entities.Orders;

namespace MiPos.Application.Orders.Responses;

internal static class OrderResponseMapper
{
    internal static OrderResponse ToResponse(Order order)
    {
        var items = order.Items.Where(item => item.Status == OrderItem.ActiveStatus).OrderBy(item => item.LineNumber)
            .Select(item => new OrderItemResponse
            {
                Id = item.Id,
                ProductId = item.ProductId,
                Name = item.ItemName,
                Barcode = item.Barcode,
                UnitOfMeasureCode = item.UnitOfMeasureCode,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal,
                Notes = item.Notes
            }).ToList();

        return new OrderResponse
        {
            Id = order.Id,
            TableId = order.RestaurantTableId,
            Number = order.Number,
            Status = order.Status,
            OpenedAt = order.OpenedAt,
            Version = order.Version,
            CurrencyCode = order.CurrencyCode,
            Total = items.Sum(item => item.LineTotal),
            Items = items
        };
    }
}
