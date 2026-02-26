using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products;

public class SearchProductsRequest
{
    public string Q { get; set; } = string.Empty;
}

/// <summary>GET /api/catalog/products/search?q= — CAT-003</summary>
public class SearchProductsEndpoint : Endpoint<SearchProductsRequest, IReadOnlyList<ProductResponse>>
{
    private readonly IProductService _service;

    public SearchProductsEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/products/search");
        AllowAnonymous();
        Description(b => b.WithTags("Products")
            .WithSummary("Search products by name or description (CAT-003)"));
    }

    public override async Task HandleAsync(SearchProductsRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Q))
        {
            await SendOkAsync(Array.Empty<ProductResponse>(), ct);
            return;
        }
        var results = await _service.SearchAsync(req.Q, ct);
        await SendOkAsync(results, ct);
    }
}
