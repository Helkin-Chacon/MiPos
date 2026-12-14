using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Catalog.Requests;

public class CreateCategoryRequest
{
    [Required]
    public string Code { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
    public int SortOrder { get; set; }
}
