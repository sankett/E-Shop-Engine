using CatalogService.Models.Requests.Products;
using CatalogService.Models.Responses;

namespace CatalogService.Application.Contracts;

public interface IProductService
{
    Task<PagedResponse<ProductResponse>> GetAllAsync(GetProductsRequest request, CancellationToken ct = default);
    Task<PagedResponse<ProductResponse>> GetAllForAdminAsync(GetProductsRequest request, CancellationToken ct = default);
    Task<ProductResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProductAdminResponse?> GetByIdForAdminAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ProductResponse>> GetByCategoryAsync(int categoryId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<ProductResponse>> GetBySubcategoryAsync(int subcategoryId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<ProductResponse>> SearchAsync(string query, CancellationToken ct = default);
    Task<IReadOnlyList<ProductResponse>> GetSpecialOffersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProductResponse>> GetFeaturedAsync(CancellationToken ct = default);
    Task<(byte[] Data, string MimeType)?> GetImageAsync(int id, CancellationToken ct = default);
    Task<ProductAdminResponse> CreateAsync(CreateProductRequest request, CancellationToken ct = default);
    Task<ProductAdminResponse?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
