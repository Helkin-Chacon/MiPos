using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MiPos.Application.Catalog.Requests;

public class UpdateCategoryRequest
{
    [Required]
    public string Code { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [JsonRequired]
    public int SortOrder { get; set; }

    [JsonRequired]
    public bool IsActive { get; set; }
}
