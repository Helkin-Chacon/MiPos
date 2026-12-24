namespace MiPos.Domain.Entities.Payments;

public class Payment
{
    public const string ChargeType = "CHARGE";
    public const string ReversalType = "REVERSAL";
    public const string ApprovedStatus = "APPROVED";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid SaleId { get; set; }
    public Guid BusinessPaymentMethodId { get; set; }
    public Guid UserId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public string Type { get; set; } = ChargeType;
    public string Status { get; set; } = ApprovedStatus;
    public decimal Amount { get; set; }
    public decimal? AmountTendered { get; set; }
    public decimal? ChangeGiven { get; set; }
    public required string PaymentMethodCodeSnapshot { get; set; }
    public required string PaymentMethodNameSnapshot { get; set; }
    public bool AffectsCashRegisterSnapshot { get; set; }
    public required string CurrencyCode { get; set; }
    public DateTime OperationAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
