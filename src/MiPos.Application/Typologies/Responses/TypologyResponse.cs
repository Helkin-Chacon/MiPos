namespace MiPos.Application.Typologies.Responses;

public class TypologyResponse
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int? ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}
