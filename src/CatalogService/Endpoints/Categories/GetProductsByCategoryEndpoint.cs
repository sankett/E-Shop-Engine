using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories;

public class GetProductsByCategoryRequest
{
    public int Id { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

/// <summary>GET /api/catalog/categories/{id}/products — CAT-004</summary>
public class GetProductsByCategoryEndpoint : Endpoint<GetProductsByCategoryRequest, IReadOnlyList<ProductResponse>>
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;

    public GetProductsByCategoryEndpoint(IProductService productService, ICategoryService categoryService)
    {
        _productService = productService;
        _categoryService = categoryService;
    }

    public override void Configure()
    {
        Get("/api/catalog/categories/{id}/products");
        AllowAnonymous();
        Description(b => b.WithTags("Categories")
            .WithSummary("Get products by category ID with pagination (CAT-004)"));
    }

    public override async Task HandleAsync(GetProductsByCategoryRequest req, CancellationToken ct)
    {
        var category = await _categoryService.GetByIdAsync(req.Id, ct);
        if (category is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        var products = await _productService.GetByCategoryAsync(req.Id, req.Page, req.PageSize, ct);
        await SendOkAsync(products, ct);
    }
}
