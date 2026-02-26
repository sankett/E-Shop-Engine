using CatalogService.Domain.Entities;

namespace CatalogService.Application.Contracts;

public interface IProductRepository
{
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? sortOrder, string? searchTerm, bool includeInactive = false,
        CancellationToken ct = default);

    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetByCategoryIdAsync(int categoryId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetBySubcategoryIdAsync(int subcategoryId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetSpecialOffersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetFeaturedAsync(CancellationToken ct = default);
    Task<int> CountByCategoryIdAsync(int categoryId, CancellationToken ct = default);
    Task<int> CountBySubcategoryIdAsync(int subcategoryId, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task DeleteAsync(Product product, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
}
