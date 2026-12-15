using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Catalog.Requests;

public class CreateComboRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required]
    public Guid? CategoryId { get; set; }

    [Required]
    public decimal? Price { get; set; }

    [Required, MinLength(1)]
    public List<CreateComboComponentRequest?> Components { get; set; } = [];
}
