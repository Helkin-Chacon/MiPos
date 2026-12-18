namespace MiPos.Domain.Entities.RestaurantTables;

public class RestaurantTable
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public int? Capacity { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long Version { get; set; } = 1;
}
