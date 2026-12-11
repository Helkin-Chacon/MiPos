namespace MiPos.Domain.Entities.Typologies;

public class Typology
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int? ParentId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
