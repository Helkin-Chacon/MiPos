using MiPos.Application.Common.Interfaces;

namespace MiPos.Application.Identity.Services;

internal static class RolePermissionQueries
{
    internal static IQueryable<string> GetPermissionCodes(IMiPosDbContext dbContext, Guid businessId, Guid roleId) =>
        from assignment in dbContext.RolePermissions
        join permission in dbContext.Permissions on assignment.PermissionId equals permission.Id
        where assignment.BusinessId == businessId && assignment.RoleId == roleId
        orderby permission.Code
        select permission.Code;
}
