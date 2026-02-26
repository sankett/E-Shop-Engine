using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products;

/// <summary>GET /api/catalog/products/featured — CAT-008</summary>
public class GetFeaturedProductsEndpoint : EndpointWithoutRequest<IReadOnlyList<ProductResponse>>
{
    private readonly IProductService _service;

    public GetFeaturedProductsEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/products/featured");
        AllowAnonymous();
        Description(b => b.WithTags("Products")
            .WithSummary("Get homepage-featured products (CAT-008)"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var products = await _service.GetFeaturedAsync(ct);
        await SendOkAsync(products, ct);
    }
}
