using MiPos.Application.RestaurantTables.Requests;
using MiPos.Application.RestaurantTables.Responses;

namespace MiPos.Application.RestaurantTables.Interfaces;

public interface IRestaurantTableService
{
    Task<List<RestaurantTableResponse>> GetTablesAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken);

    Task<List<OperationTableResponse>> GetOperationTablesAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken);

    Task<List<RestaurantTableResponse>> CreateTablesAsync(Guid businessId, Guid branchId,
        CreateRestaurantTablesRequest request, CancellationToken cancellationToken);

    Task<RestaurantTableResponse> UpdateTableAsync(Guid businessId, Guid branchId, Guid tableId,
        UpdateRestaurantTableRequest request, CancellationToken cancellationToken);
}
