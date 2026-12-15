using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Catalog.Requests;

public class ProductListRequest
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public bool? IsActive { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
