using System.ComponentModel.DataAnnotations;
using MiPos.Domain.Enums.Organization;

namespace MiPos.Application.Organization.Requests;

public class UpdateBusinessRequest
{
    [EnumDataType(typeof(InventoryMode))]
    public InventoryMode? InventoryMode { get; set; }
    [EnumDataType(typeof(PriceMode))]
    public PriceMode? PriceMode { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? LegalName { get; set; }
    public string? TaxIdentification { get; set; }
    [StringLength(500)]
    public string? LogoPath { get; set; }

    [StringLength(254), EmailAddress]
    public string? Email { get; set; }

    public bool IsActive { get; set; }
}
