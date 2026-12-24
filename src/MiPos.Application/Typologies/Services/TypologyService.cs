using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Typologies.Interfaces;
using MiPos.Application.Typologies.Responses;

namespace MiPos.Application.Typologies.Services;

public class TypologyService(IMiPosDbContext dbContext) : ITypologyService
{
    private const int RetiredComboTypeId = 14;

    public async Task<List<TypologyResponse>> GetTypologiesAsync(int? groupId, int? parentId, CancellationToken cancellationToken)
    {
        var query = dbContext.Typologies.AsNoTracking().Where(typology => typology.Id != RetiredComboTypeId);
        if (groupId is int requestedGroupId)
        {
            query = query.Where(typology => typology.GroupId == requestedGroupId);
        }

        if (parentId is int requestedParentId)
        {
            query = query.Where(typology => typology.ParentId == requestedParentId);
        }

        return await query
            .OrderBy(typology => typology.GroupId)
            .ThenBy(typology => typology.SortOrder)
            .ThenBy(typology => typology.Code)
            .Select(typology => new TypologyResponse
            {
                Id = typology.Id,
                GroupId = typology.GroupId,
                ParentId = typology.ParentId,
                Code = typology.Code,
                Name = typology.Name,
                Description = typology.Description,
                SortOrder = typology.SortOrder,
                IsActive = typology.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<TypologyResponse> GetTypologyByIdAsync(int typologyId, CancellationToken cancellationToken)
    {
        var typology = await dbContext.Typologies.AsNoTracking()
            .SingleOrDefaultAsync(typology => typology.Id == typologyId && typology.Id != RetiredComboTypeId, cancellationToken)
            ?? throw new NotFoundException("Tipología no encontrada", "No existe una tipología con ese identificador.");

        return new TypologyResponse
        {
            Id = typology.Id,
            GroupId = typology.GroupId,
            ParentId = typology.ParentId,
            Code = typology.Code,
            Name = typology.Name,
            Description = typology.Description,
            SortOrder = typology.SortOrder,
            IsActive = typology.IsActive
        };
    }
}
