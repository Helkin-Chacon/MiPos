using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Organization.Requests;

public class CreateBranchRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public int? MunicipalityId { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public int? OperationModeId { get; set; }
    public bool UsesTables { get; set; }
    public bool InventoryEnabled { get; set; }
    public string? TimeZone { get; set; }
    public bool IsActive { get; set; } = true;
}
