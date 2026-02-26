using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products.Admin;

public class GetProductByIdAdminRequest
{
    public int Id { get; set; }
}

/// <summary>GET /api/catalog/admin/products/{id} — CAT-012</summary>
public class GetProductByIdAdminEndpoint : Endpoint<GetProductByIdAdminRequest, ProductAdminResponse>
{
    private readonly IProductService _service;

    public GetProductByIdAdminEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/admin/products/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Products")
            .WithSummary("Admin: get product details with full metadata (CAT-012)"));
    }

    public override async Task HandleAsync(GetProductByIdAdminRequest req, CancellationToken ct)
    {
        var product = await _service.GetByIdForAdminAsync(req.Id, ct);
        if (product is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(product, ct);
    }
}
