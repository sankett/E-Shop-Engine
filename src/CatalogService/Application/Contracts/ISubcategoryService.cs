using CatalogService.Models.Requests.Subcategories;
using CatalogService.Models.Responses;

namespace CatalogService.Application.Contracts;

public interface ISubcategoryService
{
    Task<IReadOnlyList<SubcategoryResponse>> GetByCategoryAsync(int categoryId, CancellationToken ct = default);
    Task<IReadOnlyList<SubcategoryAdminResponse>> GetAllForAdminAsync(CancellationToken ct = default);
    Task<SubcategoryAdminResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<SubcategoryAdminResponse> CreateAsync(CreateSubcategoryRequest request, CancellationToken ct = default);
    Task<SubcategoryAdminResponse?> UpdateAsync(int id, UpdateSubcategoryRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
