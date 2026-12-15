using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MiPos.Application.Organization.Requests;

public class UpdatePosSettingsRequest
{
    [JsonRequired]
    public bool DineInEnabled { get; set; }

    [JsonRequired]
    public bool UsesTables { get; set; }

    [JsonRequired]
    public bool TakeawayEnabled { get; set; }

    [JsonRequired]
    public bool DeliveryEnabled { get; set; }

    [JsonRequired]
    public bool PackagingChargeEnabled { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal? PackagingChargeAmount { get; set; }

    [Required]
    [RegularExpression("PER_ORDER|PER_TAKEAWAY_UNIT")]
    public string PackagingChargeMode { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal? DefaultDeliveryFee { get; set; }

    [JsonRequired]
    public bool AllowDeliveryFeeOverride { get; set; }

    [Range(typeof(long), "1", "9223372036854775807")]
    public long Version { get; set; }
}
