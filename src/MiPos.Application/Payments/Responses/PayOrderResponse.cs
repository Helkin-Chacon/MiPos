namespace MiPos.Application.Payments.Responses;

public class PayOrderResponse
{
    public Guid OrderId { get; set; }
    public Guid SaleId { get; set; }
    public Guid PaymentId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public string PaymentMethodCode { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public decimal? AmountReceived { get; set; }
    public decimal? ChangeGiven { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
}
