using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Application.Organization.Interfaces;

public interface IBranchService
{
    Task<Branch> FindBranchAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken, bool allowInactive = false);

    Task<List<BranchResponse>> GetBranchesByBusinessIdAsync(Guid businessId, Guid? branchId,
        bool includeOpenCashRegisterSessions, CancellationToken cancellationToken);

    Task<BranchResponse> GetBranchByIdAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken);

    Task<BranchResponse> CreateBranchAsync(Guid businessId, CreateBranchRequest request, CancellationToken cancellationToken);

    Task<BranchResponse> UpdateBranchAsync(Guid businessId, Guid branchId, UpdateBranchRequest request, CancellationToken cancellationToken);

    Task<PosSettingsResponse> GetPosSettingsAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken);

    Task<PosSettingsResponse> UpdatePosSettingsAsync(Guid businessId, Guid branchId, UpdatePosSettingsRequest request,
        CancellationToken cancellationToken);
}
