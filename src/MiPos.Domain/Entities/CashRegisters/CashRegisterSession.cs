namespace MiPos.Domain.Entities.CashRegisters;

public class CashRegisterSession
{
    public const string OpenStatus = "OPEN";

    public const string ClosedStatus = "CLOSED";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid CashRegisterId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public Guid ResponsibleUserId { get; set; }
    public required string Status { get; set; }
    public decimal OpeningAmount { get; set; }
    public DateTime OpenedAt { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal? CountedCash { get; set; }
    public decimal? ClosingDifference { get; set; }
    public int? ClosingReasonId { get; set; }
    public string? Notes { get; set; }
    public decimal? ExpectedClosingAmount { get; set; }
    public string? ClosingSummarySnapshot { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
