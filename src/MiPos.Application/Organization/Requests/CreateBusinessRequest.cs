using System.ComponentModel.DataAnnotations;
using MiPos.Domain.Enums.Organization;

namespace MiPos.Application.Organization.Requests;

public class CreateBusinessRequest
{
    [EnumDataType(typeof(InventoryMode))]
    public InventoryMode InventoryMode { get; set; }
    [EnumDataType(typeof(PriceMode))]
    public PriceMode PriceMode { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;
    [StringLength(500)]
    public string? LogoPath { get; set; }
    [StringLength(254), EmailAddress]
    public string? Email { get; set; }
    public string? LegalName { get; set; }
    public string? TaxIdentification { get; set; }

    [Required, MinLength(1)]
    public List<InitialBranchRequest> Branches { get; set; } = [];

    [Required]
    public InitialAdministratorRequest Administrator { get; set; } = null!;
}
