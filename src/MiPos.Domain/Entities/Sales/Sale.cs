namespace MiPos.Domain.Entities.Sales;

public class Sale
{
    public const string SaleType = "SALE";
    public const string ConfirmedStatus = "CONFIRMED";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? OrderId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = SaleType;
    public string Series { get; set; } = "POS";
    public long Number { get; set; }
    public string Status { get; set; } = ConfirmedStatus;
    public string PaymentTerms { get; set; } = "IMMEDIATE";
    public required string CurrencyCode { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }
    public decimal TotalCharges { get; set; }
    public string? ChargesSnapshot { get; set; }
    public DateTime OperationAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
    public List<SaleItem> Items { get; set; } = [];
}
