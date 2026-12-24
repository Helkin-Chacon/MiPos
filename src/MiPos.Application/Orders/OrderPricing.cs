using MiPos.Application.Common.Exceptions;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Application.Orders;

internal static class OrderPricing
{
    private const decimal MaximumAmount = 9999999999999999.99m;

    internal static decimal CalculateLineTotal(decimal unitPrice, decimal quantity)
    {
        var total = decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);
        if (total > MaximumAmount)
        {
            throw new BusinessValidationException("Importe inválido", "El total de una línea supera el valor permitido.");
        }

        return total;
    }

    internal static (decimal ProductsSubtotal, decimal PackagingCharge, decimal Total) Calculate(
        IReadOnlyCollection<OrderItem> activeItems, Branch branch)
    {
        var subtotal = activeItems.Sum(item => item.LineTotal);
        var takeawayQuantity = activeItems.Where(item => item.IsTakeaway).Sum(item => item.Quantity);
        var charge = 0m;
        if (branch.PackagingChargeEnabled && branch.PackagingChargeAmount is decimal amount && amount > 0m && takeawayQuantity > 0m)
        {
            charge = branch.PackagingChargeMode == Branch.DefaultPackagingChargeMode
                ? CalculateLineTotal(amount, takeawayQuantity)
                : amount;
        }

        var total = subtotal + charge;
        if (total > MaximumAmount)
        {
            throw new BusinessValidationException("Importe inválido", "El total del pedido supera el valor permitido.");
        }

        return (subtotal, charge, total);
    }
}
