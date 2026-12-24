using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Application.Orders.Responses;

internal static class OrderResponseMapper
{
    internal static OrderResponse ToResponse(Order order, Branch branch)
    {
        var activeItems = order.Items.Where(item => item.Status == OrderItem.ActiveStatus).OrderBy(item => item.LineNumber).ToList();
        var totals = OrderPricing.Calculate(activeItems, branch);
        var items = activeItems.Select(item => new OrderItemResponse
            {
                Id = item.Id,
                ProductId = item.ProductId,
                IsTakeaway = item.IsTakeaway,
                Name = item.ItemName,
                Barcode = item.Barcode,
                UnitOfMeasureCode = item.UnitOfMeasureCode,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal,
                Notes = item.Notes,
                AddedBy = new OrderItemAuthorResponse
                {
                    UserId = item.UserId,
                    Name = item.AddedByName,
                    RoleName = item.AddedByRoleName
                },
                AddedAt = item.AddedAt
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
            OrderTypeId = order.OrderTypeId,
            ProductsSubtotal = totals.ProductsSubtotal,
            PackagingCharge = totals.PackagingCharge,
            Total = totals.Total,
            CategorySummary = activeItems.Where(item => item.CategoryId.HasValue)
                .GroupBy(item => item.CategoryId!.Value)
                .Select(category => new OrderCategorySummaryResponse
                {
                    CategoryId = category.Key,
                    Name = category.First().CategoryName ?? string.Empty,
                    Quantity = category.Sum(item => item.Quantity)
                }).ToList(),
            Items = items
        };
    }
}
