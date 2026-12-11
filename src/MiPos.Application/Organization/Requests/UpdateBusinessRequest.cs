using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Organization.Requests;

public class UpdateBusinessRequest
{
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
