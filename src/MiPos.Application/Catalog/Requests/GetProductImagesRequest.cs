using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Catalog.Requests;

public class GetProductImagesRequest
{
    [Required, MinLength(1), MaxLength(20)]
    public List<Guid> ProductIds { get; set; } = [];
}
