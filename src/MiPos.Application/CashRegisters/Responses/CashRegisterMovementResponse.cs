namespace MiPos.Application.CashRegisters.Responses;

public class CashRegisterMovementResponse
{
    public Guid Id { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public Guid UserId { get; set; }
    public int MovementTypeId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime OperationAt { get; set; }
}
