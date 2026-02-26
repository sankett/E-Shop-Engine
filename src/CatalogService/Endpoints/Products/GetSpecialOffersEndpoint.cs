using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products;

/// <summary>GET /api/catalog/products/special-offers — CAT-007</summary>
public class GetSpecialOffersEndpoint : EndpointWithoutRequest<IReadOnlyList<ProductResponse>>
{
    private readonly IProductService _service;

    public GetSpecialOffersEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/products/special-offers");
        AllowAnonymous();
        Description(b => b.WithTags("Products")
            .WithSummary("Get products marked as special offers (CAT-007)"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var products = await _service.GetSpecialOffersAsync(ct);
        await SendOkAsync(products, ct);
    }
}
