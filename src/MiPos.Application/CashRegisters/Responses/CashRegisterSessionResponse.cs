namespace MiPos.Application.CashRegisters.Responses;

public class CashRegisterSessionResponse
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public Guid CashRegisterId { get; set; }
    public string CashRegisterName { get; set; } = string.Empty;
    public Guid OpenedByUserId { get; set; }
    public Guid ResponsibleUserId { get; set; }
    public string ResponsibleUserName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal OpeningAmount { get; set; }
    public DateTime OpenedAt { get; set; }
    public long Version { get; set; }
}
