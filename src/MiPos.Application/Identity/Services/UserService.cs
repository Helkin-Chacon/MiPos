using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Requests;
using MiPos.Application.Identity.Responses;
using MiPos.Application.Organization.Interfaces;
using MiPos.Domain.Constants.Identity;
using MiPos.Domain.Entities.Identity;

namespace MiPos.Application.Identity.Services;

public class UserService(IMiPosDbContext dbContext, IRequestContext requestContext,
    IPasswordHasher<User> passwordHasher, IBranchService branches)
    : IUserService
{
    public Task<bool> IsSuperAdminAsync(CancellationToken cancellationToken) =>
        QueryCurrentSuperAdmin().AnyAsync(cancellationToken);

    public Task<List<UserResponse>> GetUsersAsync(Guid businessId, Guid? branchId, CancellationToken cancellationToken)
        => QueryUserDetails(businessId, null, branchId).ToListAsync(cancellationToken);

    public async Task<UserResponse> GetUserByIdAsync(Guid businessId, Guid? branchId, Guid userId, CancellationToken cancellationToken)
        => await QueryUserDetails(businessId, userId, branchId)
            .SingleOrDefaultAsync(cancellationToken) ?? throw BusinessUserNotFound();

    public async Task<UserResponse> CreateUserAsync(Guid businessId, Guid branchId, CreateUserRequest request, CancellationToken cancellationToken)
    {
        var role = await FindAssignableRoleAsync(businessId, request.RoleId!.Value, cancellationToken);
        await EnsureRoleAssignmentAllowedAsync(role, cancellationToken);
        await branches.FindBranchAsync(businessId, branchId, cancellationToken);
        var user = new User
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            BranchId = branchId,
            RoleId = role.Id,
            Username = request.Username.Trim(),
            NormalizedUsername = User.NormalizeUsername(request.Username),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            PasswordHash = string.Empty
        };
        await UserDetails.EnsureUsernameAvailableAsync(dbContext, user.Id, user.NormalizedUsername, cancellationToken);
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new UserResponse
        {
            Id = user.Id,
            BranchId = user.BranchId,
            Username = user.Username,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            RoleId = user.RoleId,
            RoleCode = role.Code,
            RoleName = role.Name,
            IsActive = user.IsActive
        };
    }

    public async Task UpdateUserAsync(Guid businessId, Guid? branchId, Guid userId, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await FindBusinessUserAsync(businessId, branchId, userId, cancellationToken);
        await EnsureUserIsEditableAsync(user, cancellationToken);
        var role = await FindAssignableRoleAsync(businessId, request.RoleId!.Value, cancellationToken);
        if (user.RoleId != role.Id)
        {
            await EnsureRoleAssignmentAllowedAsync(role, cancellationToken);
            await EnsureAnotherActiveAdministratorAsync(user, cancellationToken);
        }

        await UserDetails.UpdateAsync(dbContext, user, request.Username, request.FirstName, request.LastName, request.Email, cancellationToken);
        user.RoleId = role.Id;
        await UserDetails.SaveAsync(dbContext, user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdateUserStatusAsync(Guid businessId, Guid? branchId, Guid userId, bool isActive, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await FindBusinessUserAsync(businessId, branchId, userId, cancellationToken);
        await EnsureUserIsEditableAsync(user, cancellationToken);
        if (user.IsActive == isActive)
        {
            return;
        }

        if (isActive)
        {
            await FindAssignableRoleAsync(businessId, user.RoleId, cancellationToken);
        }
        else
        {
            await EnsureAnotherActiveAdministratorAsync(user, cancellationToken);
            if (user.Id == requestContext.UserId)
            {
                throw new BusinessValidationException("Estado de usuario inválido", "No puedes desactivar tu propio usuario.");
            }
        }

        user.IsActive = isActive;
        await UserDetails.SaveAsync(dbContext, user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private IQueryable<UserResponse> QueryUserDetails(Guid businessId, Guid? userId, Guid? branchId)
    {
        var actorId = requestContext.UserId;
        var superAdmin = QueryCurrentSuperAdmin();

        return from user in QueryBusinessUsers(businessId).AsNoTracking()
               join role in dbContext.Roles on new { user.RoleId, user.BusinessId }
                   equals new { RoleId = role.Id, role.BusinessId }
               where (!branchId.HasValue || user.BranchId == branchId)
                   && (userId.HasValue ? user.Id == userId.Value : role.Code != RoleCodes.SuperAdmin)
                   && ((role.Code != RoleCodes.Administrator && role.Code != RoleCodes.SuperAdmin)
                       || user.Id == actorId || superAdmin.Any())
               orderby user.NormalizedUsername
               select new UserResponse
               {
                   Id = user.Id,
                   BranchId = user.BranchId,
                   Username = user.Username,
                   FirstName = user.FirstName,
                   LastName = user.LastName,
                   Email = user.Email,
                   RoleId = user.RoleId,
                   RoleCode = role.Code,
                   RoleName = role.Name,
                   IsActive = user.IsActive
               };
    }

    private IQueryable<User> QueryBusinessUsers(Guid businessId) =>
        dbContext.Users.Where(user => user.BusinessId == businessId && user.DeletedAt == null);

    private async Task<User> FindBusinessUserAsync(Guid businessId, Guid? branchId, Guid userId,
        CancellationToken cancellationToken) =>
        await QueryBusinessUsers(businessId).SingleOrDefaultAsync(user => user.Id == userId &&
            (!branchId.HasValue || user.BranchId == branchId), cancellationToken) ?? throw BusinessUserNotFound();

    private async Task<Role> FindAssignableRoleAsync(Guid businessId, Guid roleId, CancellationToken cancellationToken)
    {
        return await dbContext.Roles.AsNoTracking().SingleOrDefaultAsync(role =>
            role.Id == roleId && role.BusinessId == businessId && role.IsActive && role.DeletedAt == null, cancellationToken)
            ?? throw new BusinessValidationException("Rol inválido", "Selecciona un rol activo del negocio.");
    }

    private async Task EnsureRoleAssignmentAllowedAsync(Role role, CancellationToken cancellationToken)
    {
        if (role.Code == RoleCodes.SuperAdmin)
        {
            throw new ForbiddenException("El rol de superadministrador se asigna al registrar el negocio.");
        }

        if (role.Code == RoleCodes.Administrator && !await QueryCurrentSuperAdmin().AnyAsync(cancellationToken))
        {
            throw new ForbiddenException("Solo el superadministrador puede asignar el rol de administrador.");
        }
    }

    private IQueryable<Guid> QueryCurrentSuperAdmin()
    {
        var actorId = requestContext.UserId;
        return from user in QueryBusinessUsers(requestContext.BusinessId)
               join role in dbContext.Roles on new { user.RoleId, user.BusinessId }
                   equals new { RoleId = role.Id, role.BusinessId }
               where user.Id == actorId && user.IsActive && role.IsActive && role.DeletedAt == null
                   && user.BranchId == null && role.Code == RoleCodes.SuperAdmin
               select user.Id;
    }

    private async Task EnsureUserIsEditableAsync(User user, CancellationToken cancellationToken)
    {
        var roleCode = await dbContext.Roles
            .Where(role => role.Id == user.RoleId && role.BusinessId == user.BusinessId)
            .Select(role => role.Code)
            .SingleAsync(cancellationToken);

        if (roleCode == RoleCodes.SuperAdmin)
        {
            throw new ForbiddenException("El superadministrador solo puede editar sus datos desde su perfil.");
        }

        if (roleCode == RoleCodes.Administrator && user.Id != requestContext.UserId &&
            !await QueryCurrentSuperAdmin().AnyAsync(cancellationToken))
        {
            throw new ForbiddenException("Solo el superadministrador puede gestionar a otros administradores.");
        }
    }

    private async Task EnsureAnotherActiveAdministratorAsync(User user, CancellationToken cancellationToken)
    {
        if (!user.IsActive)
        {
            return;
        }

        var isAdministrator = await dbContext.Roles.AnyAsync(role => role.Id == user.RoleId &&
            role.BusinessId == user.BusinessId && role.Code == RoleCodes.Administrator &&
            role.IsActive && role.DeletedAt == null, cancellationToken);

        if (isAdministrator && !await (
            from candidate in QueryBusinessUsers(user.BusinessId)
            join role in dbContext.Roles on new { candidate.RoleId, candidate.BusinessId }
                equals new { RoleId = role.Id, role.BusinessId }
            where candidate.Id != user.Id && candidate.IsActive && role.IsActive && role.DeletedAt == null &&
                (role.Code == RoleCodes.Administrator || role.Code == RoleCodes.SuperAdmin)
            select candidate.Id).AnyAsync(cancellationToken))
        {
            throw new ConflictException("Último administrador activo", "El negocio debe conservar al menos un administrador activo.");
        }
    }

    private static NotFoundException BusinessUserNotFound() =>
        new("Usuario no encontrado", "No se encontró el usuario en el negocio.");
}
