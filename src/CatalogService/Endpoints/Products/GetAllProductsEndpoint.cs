using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Products;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products;

/// <summary>GET /api/catalog/products — CAT-001</summary>
public class GetAllProductsEndpoint : Endpoint<GetProductsRequest, PagedResponse<ProductResponse>>
{
    private readonly IProductService _service;

    public GetAllProductsEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/products");
        AllowAnonymous();
        Description(b => b.WithTags("Products")
            .WithSummary("Get paginated list of active products (CAT-001)"));
    }

    public override async Task HandleAsync(GetProductsRequest req, CancellationToken ct)
    {
        var result = await _service.GetAllAsync(req, ct);
        await SendOkAsync(result, ct);
    }
}
