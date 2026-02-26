using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products;

public class GetProductByIdRequest
{
    public int Id { get; set; }
}

/// <summary>GET /api/catalog/products/{id} — CAT-002</summary>
public class GetProductByIdEndpoint : Endpoint<GetProductByIdRequest, ProductResponse>
{
    private readonly IProductService _service;

    public GetProductByIdEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/products/{id}");
        AllowAnonymous();
        Description(b => b.WithTags("Products")
            .WithSummary("Get product details by ID (CAT-002)"));
    }

    public override async Task HandleAsync(GetProductByIdRequest req, CancellationToken ct)
    {
        var product = await _service.GetByIdAsync(req.Id, ct);
        if (product is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(product, ct);
    }
}
