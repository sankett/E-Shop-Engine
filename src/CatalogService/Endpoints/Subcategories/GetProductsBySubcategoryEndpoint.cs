using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories;

public class GetProductsBySubcategoryRequest
{
    public int Id { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

/// <summary>GET /api/catalog/subcategories/{id}/products — CAT-005</summary>
public class GetProductsBySubcategoryEndpoint : Endpoint<GetProductsBySubcategoryRequest, IReadOnlyList<ProductResponse>>
{
    private readonly IProductService _productService;
    private readonly ISubcategoryService _subcategoryService;

    public GetProductsBySubcategoryEndpoint(IProductService productService, ISubcategoryService subcategoryService)
    {
        _productService = productService;
        _subcategoryService = subcategoryService;
    }

    public override void Configure()
    {
        Get("/api/catalog/subcategories/{id}/products");
        AllowAnonymous();
        Description(b => b.WithTags("Subcategories")
            .WithSummary("Get products by subcategory ID with pagination (CAT-005)"));
    }

    public override async Task HandleAsync(GetProductsBySubcategoryRequest req, CancellationToken ct)
    {
        var subcategory = await _subcategoryService.GetByIdAsync(req.Id, ct);
        if (subcategory is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        var products = await _productService.GetBySubcategoryAsync(req.Id, req.Page, req.PageSize, ct);
        await SendOkAsync(products, ct);
    }
}
