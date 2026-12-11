using MiPos.Application.Identity.Requests;
using MiPos.Application.Identity.Responses;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Application.Identity.Interfaces;

public interface IRoleService
{
    Task<Role> AddDefaultRolesAsync(Business business, CancellationToken cancellationToken);
    Task<List<PermissionResponse>> GetPermissionsAsync(CancellationToken cancellationToken);
    Task<List<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken);
    Task UpdateRolePermissionsAsync(Guid roleId, UpdateRolePermissionsRequest request, CancellationToken cancellationToken);
}
