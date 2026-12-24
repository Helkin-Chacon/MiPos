using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.CashRegisters.Interfaces;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Orders;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Payments.Interfaces;
using MiPos.Application.Payments.Requests;
using MiPos.Application.Payments.Responses;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Payments;
using MiPos.Domain.Entities.Sales;

namespace MiPos.Application.Payments.Services;

public class PaymentsService(IMiPosDbContext dbContext, ICashRegisterSessionService sessions,
    IRequestContext requestContext, IBranchService branches)
    : IPaymentsService
{
    public async Task<PayOrderResponse> PayOrderAsync(Guid businessId, Guid branchId, Guid orderId,
        PayOrderRequest request, CancellationToken cancellationToken)
    {
        var sessionId = await sessions.GetCurrentCashRegisterSessionIdAsync(businessId, branchId, cancellationToken)
            ?? throw new ConflictException("Caja cerrada", "Abre un turno en esta sede antes de cobrar.");

        var order = await dbContext.Orders.Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == orderId && item.BusinessId == businessId &&
                item.BranchId == branchId, cancellationToken)
            ?? throw new NotFoundException("Pedido no encontrado", "No existe un pedido con ese identificador en la sede.");

        if (order.Status != Order.OpenStatus)
        {
            throw new ConflictException("Pedido cerrado", "Solo se puede cobrar un pedido abierto.");
        }

        var items = order.Items.Where(item => item.Status == OrderItem.ActiveStatus)
            .OrderBy(item => item.LineNumber).ToList();
        var branch = await branches.FindBranchAsync(businessId, branchId, cancellationToken);
        var totals = OrderPricing.Calculate(items, branch);
        var total = totals.Total;
        if (total <= 0)
        {
            throw new BusinessValidationException("Total inválido", "El pedido debe tener un total positivo dentro del valor permitido.");
        }

        var methodCode = request.PaymentMethodCode ?? PaymentMethod.CashCode;
        if (methodCode is not (PaymentMethod.CashCode or PaymentMethod.BankTransferCode))
        {
            throw new BusinessValidationException("Medio de pago inválido", "Selecciona efectivo o transferencia bancaria.");
        }

        decimal? amountReceived = null;
        if (methodCode == PaymentMethod.CashCode)
        {
            if (request.AmountReceived is not decimal received || decimal.Round(received, 2) != received || received < total)
            {
                throw new BusinessValidationException("Efectivo inválido", "El monto recibido debe cubrir el total y admitir hasta dos decimales.");
            }

            amountReceived = received;
        }

        var method = await (
            from configured in dbContext.BusinessPaymentMethods.AsNoTracking()
            join paymentMethod in dbContext.PaymentMethods.AsNoTracking()
                on configured.PaymentMethodId equals paymentMethod.Id
            where configured.BusinessId == businessId && configured.IsActive && configured.DeletedAt == null &&
                paymentMethod.Code == methodCode && paymentMethod.IsActive
            select new { configured.Id, paymentMethod.Code, paymentMethod.Name, paymentMethod.AffectsCashRegister })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ConflictException("Medio de pago desactivado", "El negocio no tiene habilitado ese medio de pago.");

        await using var transaction = await dbContext.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await sessions.LockOpenSessionAsync(businessId, branchId, sessionId, cancellationToken);

        var now = DateTime.UtcNow;
        var userId = requestContext.UserId;
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            BranchId = branchId,
            OrderId = order.Id,
            CashRegisterSessionId = sessionId,
            UserId = userId,
            CurrencyCode = order.CurrencyCode,
            Subtotal = totals.ProductsSubtotal,
            TotalCharges = totals.PackagingCharge,
            ChargesSnapshot = totals.PackagingCharge > 0m
                ? JsonSerializer.Serialize(new
                {
                    packagingCharge = new
                    {
                        mode = branch.PackagingChargeMode,
                        unitAmount = branch.PackagingChargeAmount,
                        amount = totals.PackagingCharge
                    }
                }, JsonSerializerOptions.Web)
                : null,
            Total = total,
            OperationAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        sale.Items = items.ConvertAll(item => new SaleItem
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            SaleId = sale.Id,
            ProductId = item.ProductId,
            OrderItemId = item.Id,
            LineNumber = item.LineNumber,
            IsTakeaway = item.IsTakeaway,
            Barcode = item.Barcode,
            ItemName = item.ItemName,
            UnitOfMeasureCode = item.UnitOfMeasureCode,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            LineSubtotal = item.LineSubtotal,
            LineTotal = item.LineTotal,
            ComboComponentsSnapshot = item.ComboComponentsSnapshot
        });

        var change = amountReceived - total;
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            SaleId = sale.Id,
            BusinessPaymentMethodId = method.Id,
            UserId = userId,
            CashRegisterSessionId = sessionId,
            Amount = total,
            AmountTendered = amountReceived,
            ChangeGiven = change,
            PaymentMethodCodeSnapshot = method.Code,
            PaymentMethodNameSnapshot = method.Name,
            AffectsCashRegisterSnapshot = method.AffectsCashRegister,
            CurrencyCode = order.CurrencyCode,
            OperationAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        order.Status = Order.ClosedStatus;
        order.ClosedByUserId = userId;
        order.ClosedAt = now;
        order.UpdatedAt = now;
        order.Version++;

        dbContext.Sales.Add(sale);
        dbContext.Payments.Add(payment);
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new PayOrderResponse
        {
            OrderId = order.Id,
            SaleId = sale.Id,
            PaymentId = payment.Id,
            CashRegisterSessionId = sessionId,
            PaymentMethodCode = method.Code,
            AmountPaid = total,
            AmountReceived = amountReceived,
            ChangeGiven = change,
            CurrencyCode = order.CurrencyCode
        };
    }
}
