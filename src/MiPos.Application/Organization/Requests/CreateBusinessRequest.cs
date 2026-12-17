using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Organization.Requests;

public class CreateBusinessRequest
{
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
