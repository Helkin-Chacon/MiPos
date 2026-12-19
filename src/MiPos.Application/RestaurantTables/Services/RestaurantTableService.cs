using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.RestaurantTables.Interfaces;
using MiPos.Application.RestaurantTables.Requests;
using MiPos.Application.RestaurantTables.Responses;
using MiPos.Domain.Entities.RestaurantTables;

namespace MiPos.Application.RestaurantTables.Services;

public class RestaurantTableService(IMiPosDbContext dbContext, IProfileService profiles) : IRestaurantTableService
{
    public async Task<List<RestaurantTableResponse>> GetTablesAsync(Guid businessId, Guid branchId,
        CancellationToken cancellationToken)
    {
        await EnsureBranchAccessAsync(businessId, branchId, cancellationToken);
        var tables = await BranchTables(businessId, branchId).AsNoTracking()
            .OrderBy(table => table.SortOrder).ThenBy(table => table.Code).ThenBy(table => table.Id)
            .ToListAsync(cancellationToken);
        return tables.ConvertAll(ToResponse);
    }

    public async Task<List<RestaurantTableResponse>> CreateTablesAsync(Guid businessId, Guid branchId,
        CreateRestaurantTablesRequest request, CancellationToken cancellationToken)
    {
        await EnsureBranchAccessAsync(businessId, branchId, cancellationToken);
        if (!await dbContext.Branches.AnyAsync(branch => branch.Id == branchId && branch.BusinessId == businessId &&
            branch.UsesTables, cancellationToken))
        {
            throw new BusinessValidationException("Manejo de mesas desactivado",
                "Activa el manejo de mesas para crear mesas en la sede.");
        }

        var existingTables = await BranchTables(businessId, branchId)
            .Select(table => new { table.Code, table.SortOrder }).ToListAsync(cancellationToken);
        var sortOrder = existingTables.Count == 0 ? 0 : existingTables.Max(table => table.SortOrder);
        if (sortOrder > int.MaxValue - request.TableCount)
        {
            throw new ConflictException("Orden de mesas agotado", "Ajusta el orden de las mesas existentes antes de agregar más.");
        }

        var codes = existingTables.Select(table => table.Code).ToHashSet(StringComparer.Ordinal);
        var number = (long)sortOrder;
        var now = DateTime.UtcNow;
        var created = new List<RestaurantTable>(request.TableCount);
        for (var index = 0; index < request.TableCount; index++)
        {
            do
            {
                number++;
            }
            while (!codes.Add(number.ToString(CultureInfo.InvariantCulture)));

            created.Add(RestaurantTable.CreateNumbered(businessId, branchId, number, ++sortOrder, now));
        }

        dbContext.RestaurantTables.AddRange(created);
        await dbContext.SaveChangesAsync(cancellationToken);
        return created.ConvertAll(ToResponse);
    }

    public async Task<RestaurantTableResponse> UpdateTableAsync(Guid businessId, Guid branchId, Guid tableId,
        UpdateRestaurantTableRequest request, CancellationToken cancellationToken)
    {
        await EnsureBranchAccessAsync(businessId, branchId, cancellationToken);
        var table = await BranchTables(businessId, branchId)
            .SingleOrDefaultAsync(item => item.Id == tableId, cancellationToken)
            ?? throw new NotFoundException("Mesa no encontrada", "No existe una mesa con ese identificador en la sede.");

        if (table.Version != request.Version)
        {
            throw new ConflictException("Mesa actualizada", "Consulta la versión actual de la mesa antes de guardar.");
        }

        table.Code = request.Code.Trim();
        table.Name = request.Name.Trim();
        table.SortOrder = request.SortOrder;
        table.IsActive = request.IsActive;
        table.UpdatedAt = DateTime.UtcNow;
        table.Version++;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(table);
    }

    private async Task EnsureBranchAccessAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetCurrentUserAsync(cancellationToken);
        if (profile.BusinessId != businessId || !profile.Branches.Any(branch => branch.Id == branchId))
        {
            throw new NotFoundException("Sede no encontrada", "No existe una sede disponible con ese identificador.");
        }
    }

    private IQueryable<RestaurantTable> BranchTables(Guid businessId, Guid branchId) =>
        dbContext.RestaurantTables.Where(table => table.BusinessId == businessId && table.BranchId == branchId);

    private static RestaurantTableResponse ToResponse(RestaurantTable table) => new()
    {
        Id = table.Id,
        BusinessId = table.BusinessId,
        BranchId = table.BranchId,
        Code = table.Code,
        Name = table.Name,
        SortOrder = table.SortOrder,
        IsActive = table.IsActive,
        CreatedAt = table.CreatedAt,
        UpdatedAt = table.UpdatedAt,
        Version = table.Version
    };
}
