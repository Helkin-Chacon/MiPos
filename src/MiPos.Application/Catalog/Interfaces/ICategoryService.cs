using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;

namespace MiPos.Application.Catalog.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryResponse>> GetCategoriesAsync(Guid businessId, bool? isActive, CancellationToken cancellationToken);
    Task<CategoryResponse> GetCategoryAsync(Guid businessId, Guid categoryId, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateCategoryAsync(Guid businessId, CreateCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse> UpdateCategoryAsync(Guid businessId, Guid categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken);
}
