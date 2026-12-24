using MiPos.Domain.Enums.Organization;

namespace MiPos.Application.Organization.Responses;

public class BusinessResponse
{
    public InventoryMode InventoryMode { get; set; }
    public PriceMode PriceMode { get; set; }

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public string? Email { get; set; }
    public string? LegalName { get; set; }
    public string? TaxIdentification { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; }
}
