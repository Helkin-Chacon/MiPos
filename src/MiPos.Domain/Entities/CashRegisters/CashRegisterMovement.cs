namespace MiPos.Domain.Entities.CashRegisters;

public class CashRegisterMovement
{
    public const string RecordedStatus = "RECORDED";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public Guid UserId { get; set; }
    public int MovementTypeId { get; set; }
    public decimal Amount { get; set; }
    public required string Reason { get; set; }
    public string Status { get; set; } = RecordedStatus;
    public DateTime OperationAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
