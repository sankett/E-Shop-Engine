using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Products;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products.Admin;

public class UpdateProductEndpointRequest : UpdateProductRequest
{
    public int Id { get; set; }
}

/// <summary>PUT /api/catalog/admin/products/{id} — CAT-014</summary>
public class UpdateProductEndpoint : Endpoint<UpdateProductEndpointRequest, ProductAdminResponse>
{
    private readonly IProductService _service;

    public UpdateProductEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Put("/api/catalog/admin/products/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Products")
            .WithSummary("Admin: update existing product (CAT-014)"));
    }

    public override async Task HandleAsync(UpdateProductEndpointRequest req, CancellationToken ct)
    {
        var updated = await _service.UpdateAsync(req.Id, req, ct);
        if (updated is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(updated, ct);
    }
}
