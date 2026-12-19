using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MiPos.Application.RestaurantTables.Requests;

public class UpdateRestaurantTableRequest
{
    [Required]
    public string Code { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    [JsonRequired]
    [Range(0, int.MaxValue)]
    public int SortOrder { get; set; }

    [JsonRequired]
    public bool IsActive { get; set; }

    [Range(typeof(long), "1", "9223372036854775807")]
    public long Version { get; set; }
}
