namespace MiPos.Domain.Entities.Organization;

public class Branch
{
    public const string DefaultPackagingChargeMode = "PER_TAKEAWAY_UNIT";

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public required string Name { get; set; }
    public int? DepartmentId { get; set; }
    public int? MunicipalityId { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public int OperationModeId { get; set; }
    public bool UsesTables { get; set; }
    public bool DineInEnabled { get; set; } = true;
    public bool TakeawayEnabled { get; set; } = true;
    public bool DeliveryEnabled { get; set; } = true;
    public bool PackagingChargeEnabled { get; set; }
    public decimal? PackagingChargeAmount { get; set; }
    public string PackagingChargeMode { get; set; } = DefaultPackagingChargeMode;
    public decimal? DefaultDeliveryFee { get; set; }
    public bool AllowDeliveryFeeOverride { get; set; } = true;
    public bool InventoryEnabled { get; set; }
    public string? TimeZone { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long Version { get; set; } = 1;
}
