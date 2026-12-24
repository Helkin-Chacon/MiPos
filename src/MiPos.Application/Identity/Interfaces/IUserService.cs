using MiPos.Application.Identity.Requests;
using MiPos.Application.Identity.Responses;

namespace MiPos.Application.Identity.Interfaces;

public interface IUserService
{
    Task<bool> IsSuperAdminAsync(CancellationToken cancellationToken);

    Task<List<UserResponse>> GetUsersAsync(Guid businessId, Guid? branchId, CancellationToken cancellationToken);
    Task<UserResponse> GetUserByIdAsync(Guid businessId, Guid? branchId, Guid userId, CancellationToken cancellationToken);
    Task<UserResponse> CreateUserAsync(Guid businessId, Guid branchId, CreateUserRequest request, CancellationToken cancellationToken);
    Task UpdateUserAsync(Guid businessId, Guid? branchId, Guid userId, UpdateUserRequest request, CancellationToken cancellationToken);
    Task UpdateUserStatusAsync(Guid businessId, Guid? branchId, Guid userId, bool isActive, CancellationToken cancellationToken);
}
