namespace MiPos.Application.Organization.Responses;

public class PosSettingsResponse
{
    public Guid BranchId { get; set; }
    public bool DineInEnabled { get; set; }
    public bool UsesTables { get; set; }
    public bool TakeawayEnabled { get; set; }
    public bool DeliveryEnabled { get; set; }
    public bool PackagingChargeEnabled { get; set; }
    public decimal? PackagingChargeAmount { get; set; }
    public string PackagingChargeMode { get; set; } = string.Empty;
    public decimal? DefaultDeliveryFee { get; set; }
    public bool AllowDeliveryFeeOverride { get; set; }
    public long Version { get; set; }
}
