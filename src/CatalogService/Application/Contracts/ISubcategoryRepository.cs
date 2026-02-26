using CatalogService.Domain.Entities;

namespace CatalogService.Application.Contracts;

public interface ISubcategoryRepository
{
    Task<IReadOnlyList<Subcategory>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Subcategory>> GetByCategoryIdAsync(int categoryId, CancellationToken ct = default);
    Task<Subcategory?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Subcategory subcategory, CancellationToken ct = default);
    Task UpdateAsync(Subcategory subcategory, CancellationToken ct = default);
    Task DeleteAsync(Subcategory subcategory, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> HasProductsAsync(int id, CancellationToken ct = default);
}
