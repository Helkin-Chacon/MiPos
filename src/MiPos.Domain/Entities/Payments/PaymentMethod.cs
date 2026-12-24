namespace MiPos.Domain.Entities.Payments;

public class PaymentMethod
{
    public static readonly Guid CashId = new("73b716bf-2be6-4d69-a121-d614e4286380");
    public static readonly Guid BankTransferId = new("c4b17efa-4372-4e8a-b04a-33060834f3e1");
    public const string CashCode = "CASH";
    public const string BankTransferCode = "BANK_TRANSFER";

    public Guid Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool AffectsCashRegister { get; set; }
    public bool RequiresReference { get; set; }
    public bool IsActive { get; set; } = true;
}
