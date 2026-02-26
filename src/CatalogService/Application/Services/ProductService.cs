using CatalogService.Application.Contracts;
using CatalogService.Domain.Entities;
using CatalogService.Models.Requests.Products;
using CatalogService.Models.Responses;
using Mapster;

namespace CatalogService.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;

    public ProductService(IProductRepository products, ICategoryRepository categories)
    {
        _products = products;
        _categories = categories;
    }

    public async Task<PagedResponse<ProductResponse>> GetAllAsync(GetProductsRequest request, CancellationToken ct = default)
    {
        var (items, totalCount) = await _products.GetPagedAsync(
            request.Page, request.PageSize, request.SortOrder, request.SearchTerm,
            includeInactive: false, ct);

        return new PagedResponse<ProductResponse>
        {
            Items = items.Adapt<List<ProductResponse>>(),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }

    public async Task<PagedResponse<ProductResponse>> GetAllForAdminAsync(GetProductsRequest request, CancellationToken ct = default)
    {
        var (items, totalCount) = await _products.GetPagedAsync(
            request.Page, request.PageSize, request.SortOrder, request.SearchTerm,
            includeInactive: true, ct);

        return new PagedResponse<ProductResponse>
        {
            Items = items.Adapt<List<ProductResponse>>(),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }

    public async Task<ProductResponse?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct);
        return product?.Adapt<ProductResponse>();
    }

    public async Task<ProductAdminResponse?> GetByIdForAdminAsync(int id, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct);
        return product?.Adapt<ProductAdminResponse>();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetByCategoryAsync(int categoryId, int page, int pageSize, CancellationToken ct = default)
    {
        var products = await _products.GetByCategoryIdAsync(categoryId, page, pageSize, ct);
        return products.Adapt<List<ProductResponse>>();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetBySubcategoryAsync(int subcategoryId, int page, int pageSize, CancellationToken ct = default)
    {
        var products = await _products.GetBySubcategoryIdAsync(subcategoryId, page, pageSize, ct);
        return products.Adapt<List<ProductResponse>>();
    }

    public async Task<IReadOnlyList<ProductResponse>> SearchAsync(string query, CancellationToken ct = default)
    {
        var products = await _products.SearchAsync(query, ct);
        return products.Adapt<List<ProductResponse>>();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetSpecialOffersAsync(CancellationToken ct = default)
    {
        var products = await _products.GetSpecialOffersAsync(ct);
        return products.Adapt<List<ProductResponse>>();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetFeaturedAsync(CancellationToken ct = default)
    {
        var products = await _products.GetFeaturedAsync(ct);
        return products.Adapt<List<ProductResponse>>();
    }

    public async Task<(byte[] Data, string MimeType)?> GetImageAsync(int id, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null || product.ImageData is null || product.ImageMimeType is null)
            return null;
        return (product.ImageData, product.ImageMimeType);
    }

    public async Task<ProductAdminResponse> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        var product = new Product
        {
            Name = request.Name,
            CatalogNumber = request.CatalogNumber,
            Description = request.Description,
            Price = request.Price,
            NumberInStock = request.NumberInStock,
            ShowAsSpecialOffer = request.ShowAsSpecialOffer,
            ShowAtMainPage = request.ShowAtMainPage,
            CategoryId = request.CategoryId,
            SubcategoryId = request.SubcategoryId,
            Created = DateTime.UtcNow
        };

        if (!string.IsNullOrEmpty(request.ImageBase64) && !string.IsNullOrEmpty(request.ImageMimeType))
        {
            product.ImageData = Convert.FromBase64String(request.ImageBase64);
            product.ImageMimeType = request.ImageMimeType;
        }

        await _products.AddAsync(product, ct);

        // Reload with navigation properties for response
        var created = await _products.GetByIdAsync(product.Id, ct);
        return created!.Adapt<ProductAdminResponse>();
    }

    public async Task<ProductAdminResponse?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null) return null;

        product.Name = request.Name;
        product.CatalogNumber = request.CatalogNumber;
        product.Description = request.Description;
        product.Price = request.Price;
        product.NumberInStock = request.NumberInStock;
        product.ShowAsSpecialOffer = request.ShowAsSpecialOffer;
        product.ShowAtMainPage = request.ShowAtMainPage;
        product.CategoryId = request.CategoryId;
        product.SubcategoryId = request.SubcategoryId;
        product.Edited = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(request.ImageBase64) && !string.IsNullOrEmpty(request.ImageMimeType))
        {
            product.ImageData = Convert.FromBase64String(request.ImageBase64);
            product.ImageMimeType = request.ImageMimeType;
        }

        await _products.UpdateAsync(product, ct);
        return product.Adapt<ProductAdminResponse>();
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null) return false;
        await _products.DeleteAsync(product, ct);
        return true;
    }
}
