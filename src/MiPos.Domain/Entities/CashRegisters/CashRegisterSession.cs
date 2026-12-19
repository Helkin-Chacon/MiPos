namespace MiPos.Domain.Entities.CashRegisters;

public class CashRegisterSession
{
    public const string OpenStatus = "OPEN";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid CashRegisterId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public Guid ResponsibleUserId { get; set; }
    public required string Status { get; set; }
    public decimal OpeningAmount { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
