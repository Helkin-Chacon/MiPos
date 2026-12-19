using System.Globalization;

namespace MiPos.Domain.Entities.RestaurantTables;

public class RestaurantTable
{
    public const int MaximumBatchSize = 1000;

    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;

    public static RestaurantTable CreateNumbered(Guid businessId, Guid branchId, long number, int sortOrder, DateTime now)
    {
        var code = number.ToString(CultureInfo.InvariantCulture);
        return new RestaurantTable
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            BranchId = branchId,
            Code = code,
            Name = $"Mesa {code}",
            SortOrder = sortOrder,
            CreatedAt = now,
            UpdatedAt = now
        };
    }
}
