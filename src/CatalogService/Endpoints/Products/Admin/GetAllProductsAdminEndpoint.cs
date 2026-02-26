using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Products;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products.Admin;

/// <summary>GET /api/catalog/admin/products — CAT-011</summary>
public class GetAllProductsAdminEndpoint : Endpoint<GetProductsRequest, PagedResponse<ProductResponse>>
{
    private readonly IProductService _service;

    public GetAllProductsAdminEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/admin/products");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Products")
            .WithSummary("Admin: get all products including inactive (CAT-011)"));
    }

    public override async Task HandleAsync(GetProductsRequest req, CancellationToken ct)
    {
        var result = await _service.GetAllForAdminAsync(req, ct);
        await SendOkAsync(result, ct);
    }
}
