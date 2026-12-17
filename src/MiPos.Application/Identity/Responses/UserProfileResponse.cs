namespace MiPos.Application.Identity.Responses;

public class UserProfileResponse
{
    public Guid Id { get; set; }
    public required string Username { get; set; }
    public required string FirstName { get; set; }
    public string? LastName { get; set; }
    public required string Email { get; set; }
    public Guid BusinessId { get; set; }
    public Guid? BranchId { get; set; }
    public List<ProfileBranchResponse> Branches { get; set; } = [];
    public required string RoleCode { get; set; }
    public required string RoleName { get; set; }
    public List<string> Permissions { get; set; } = [];
}
