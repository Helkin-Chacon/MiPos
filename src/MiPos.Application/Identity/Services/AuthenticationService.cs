using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Models;
using MiPos.Application.Identity.Requests;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Application.Identity.Services;

public class AuthenticationService(IMiPosDbContext dbContext, IPasswordHasher<User> hasher) : IAuthenticationService
{
    public async Task<AuthenticatedUser?> AuthenticateAsync(LoginRequest request,
        CancellationToken cancellationToken)
    {
        var username = User.NormalizeUsername(request.Username);
        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(user =>
            user.NormalizedUsername == username && user.IsActive && user.DeletedAt == null,
            cancellationToken);
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        var businessIsActive = await dbContext.Businesses.AnyAsync(business =>
            business.Id == user.BusinessId && business.IsActive && business.DeletedAt == null, cancellationToken);
        if (!businessIsActive)
        {
            return null;
        }

        var roleCode = await dbContext.Roles
            .Where(role => role.Id == user.RoleId && role.BusinessId == user.BusinessId && role.IsActive && role.DeletedAt == null)
            .Select(role => role.Code).SingleOrDefaultAsync(cancellationToken);
        if (roleCode is null || (roleCode == RoleCodes.SuperAdmin && user.BranchId.HasValue) ||
            (roleCode != RoleCodes.SuperAdmin && !await dbContext.Branches.AnyAsync(branch =>
                branch.Id == user.BranchId && branch.BusinessId == user.BusinessId &&
                branch.IsActive && branch.DeletedAt == null, cancellationToken)))
        {
            return null;
        }

        var permissions = await RolePermissionQueries.GetPermissionCodes(dbContext, user.BusinessId, user.RoleId)
            .ToListAsync(cancellationToken);

        return new AuthenticatedUser
        {
            UserId = user.Id,
            BusinessId = user.BusinessId,
            RoleCode = roleCode,
            Permissions = permissions
        };
    }
}
