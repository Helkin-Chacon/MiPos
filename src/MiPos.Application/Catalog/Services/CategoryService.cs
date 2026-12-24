using Microsoft.EntityFrameworkCore;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Entities.Catalog;

namespace MiPos.Application.Catalog.Services;

public class CategoryService(IMiPosDbContext dbContext) : ICategoryService
{
    public async Task<List<CategoryResponse>> GetCategoriesAsync(
        Guid businessId, bool? isActive, CancellationToken cancellationToken)
    {
        var query = dbContext.Categories.AsNoTracking().Where(category => category.BusinessId == businessId);
        if (isActive is bool active)
        {
            query = query.Where(category => category.IsActive == active);
        }

        var categories = await query.OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Name)
            .ThenBy(category => category.Id)
            .ToListAsync(cancellationToken);

        return categories.ConvertAll(ToResponse);
    }

    public async Task<CategoryResponse> GetCategoryAsync(
        Guid businessId, Guid categoryId, CancellationToken cancellationToken)
    {
        var category = await FindCategoryAsync(dbContext.Categories.AsNoTracking(), businessId, categoryId, cancellationToken);
        return ToResponse(category);
    }

    public async Task<CategoryResponse> CreateCategoryAsync(
        Guid businessId, CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var category = new Category
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Code = request.Code.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            SortOrder = request.SortOrder,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task<CategoryResponse> UpdateCategoryAsync(
        Guid businessId, Guid categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await FindCategoryAsync(dbContext.Categories, businessId, categoryId, cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();
        if (category.Code == CategoryCodes.Combos && (code != CategoryCodes.Combos || !request.IsActive) ||
            category.Code != CategoryCodes.Combos && code == CategoryCodes.Combos)
        {
            throw new BusinessValidationException("Categoría reservada",
                "El código COMBOS está reservado y su categoría debe permanecer activa.");
        }

        category.Code = code;
        category.Name = request.Name.Trim();
        category.Description = request.Description?.Trim();
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;
        category.UpdatedAt = DateTime.UtcNow;
        category.Version++;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    private static async Task<Category> FindCategoryAsync(
        IQueryable<Category> categories, Guid businessId, Guid categoryId, CancellationToken cancellationToken)
    {
        return await categories.SingleOrDefaultAsync(
            category => category.Id == categoryId && category.BusinessId == businessId, cancellationToken)
            ?? throw new NotFoundException("Categoría no encontrada", "No existe una categoría con ese identificador.");
    }

    private static CategoryResponse ToResponse(Category category) => new()
    {
        Id = category.Id,
        BusinessId = category.BusinessId,
        Code = category.Code,
        Name = category.Name,
        Description = category.Description,
        SortOrder = category.SortOrder,
        IsActive = category.IsActive,
        CreatedAt = category.CreatedAt,
        UpdatedAt = category.UpdatedAt
    };
}
