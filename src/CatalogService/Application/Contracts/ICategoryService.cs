using CatalogService.Models.Requests.Categories;
using CatalogService.Models.Responses;

namespace CatalogService.Application.Contracts;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> GetTreeAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CategoryAdminResponse>> GetAllForAdminAsync(CancellationToken ct = default);
    Task<CategoryAdminResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CategoryAdminResponse> CreateAsync(CreateCategoryRequest request, CancellationToken ct = default);
    Task<CategoryAdminResponse?> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
