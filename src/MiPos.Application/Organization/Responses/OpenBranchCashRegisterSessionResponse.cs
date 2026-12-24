namespace MiPos.Application.Organization.Responses;

public class OpenBranchCashRegisterSessionResponse
{
    public Guid Id { get; set; }
    public DateTime OpenedAt { get; set; }
    public Guid ResponsibleUserId { get; set; }
    public string ResponsibleUserName { get; set; } = string.Empty;
}
