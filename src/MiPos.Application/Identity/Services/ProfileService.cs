using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Requests;
using MiPos.Application.Identity.Responses;
using MiPos.Domain.Constants.Identity;
using MiPos.Domain.Entities.Identity;

namespace MiPos.Application.Identity.Services;

public class ProfileService(IMiPosDbContext dbContext, IRequestContext requestContext, IPasswordHasher<User> passwordHasher)
    : IProfileService
{
    public async Task<UserProfileResponse> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var result = await (
            from user in QueryCurrentUser().AsNoTracking()
            join role in dbContext.Roles on new { user.RoleId, user.BusinessId } equals new { RoleId = role.Id, role.BusinessId }
            select new
            {
                user.RoleId,
                Profile = new UserProfileResponse
                {
                    Id = user.Id,
                    Username = user.Username,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    BusinessId = user.BusinessId,
                    BranchId = user.BranchId,
                    RoleCode = role.Code,
                    RoleName = role.Name
                }
            }).SingleOrDefaultAsync(cancellationToken) ?? throw UserNotFound();

        result.Profile.Permissions = await RolePermissionQueries
            .GetPermissionCodes(dbContext, result.Profile.BusinessId, result.RoleId)
            .ToListAsync(cancellationToken);
        var profile = result.Profile;
        var isSuperAdmin = profile.RoleCode == RoleCodes.SuperAdmin;
        profile.Branches = await dbContext.Branches.AsNoTracking()
            .Where(branch => branch.BusinessId == profile.BusinessId && branch.IsActive &&
                branch.DeletedAt == null && (isSuperAdmin || branch.Id == profile.BranchId))
            .OrderBy(branch => branch.Name)
            .ThenBy(branch => branch.Id)
            .Select(branch => new ProfileBranchResponse { Id = branch.Id, Name = branch.Name })
            .ToListAsync(cancellationToken);

        return profile;
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await FindCurrentUserAsync(cancellationToken);
        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            throw new BusinessValidationException("Contraseña incorrecta", "La contraseña actual no es válida.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        await UserDetails.SaveAsync(dbContext, user, cancellationToken);
    }

    public async Task UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await FindCurrentUserAsync(cancellationToken);
        await UserDetails.UpdateAsync(dbContext, user, request.Username, request.FirstName, request.LastName, request.Email, cancellationToken);
        await UserDetails.SaveAsync(dbContext, user, cancellationToken);
    }

    private IQueryable<User> QueryCurrentUser()
    {
        var userId = requestContext.UserId;
        var businessId = requestContext.BusinessId;
        return dbContext.Users.Where(user => user.Id == userId && user.BusinessId == businessId &&
            user.IsActive && user.DeletedAt == null);
    }

    private async Task<User> FindCurrentUserAsync(CancellationToken cancellationToken) =>
        await QueryCurrentUser().SingleOrDefaultAsync(cancellationToken) ?? throw UserNotFound();

    private static NotFoundException UserNotFound() =>
        new("Usuario no encontrado", "No se encontró el usuario autenticado.");
}
