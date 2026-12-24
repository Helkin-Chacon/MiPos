namespace MiPos.Domain.Entities.CashRegisters;

public class CashRegister
{
    public const string MainCode = "MAIN";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long Version { get; set; } = 1;

    public static CashRegister CreateMain(Guid businessId, Guid branchId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        BusinessId = businessId,
        BranchId = branchId,
        Code = MainCode,
        Name = "Caja principal",
        CreatedAt = now,
        UpdatedAt = now
    };
}
