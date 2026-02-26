using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Products;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Products.Admin;

/// <summary>POST /api/catalog/admin/products — CAT-013</summary>
public class CreateProductEndpoint : Endpoint<CreateProductRequest, ProductAdminResponse>
{
    private readonly IProductService _service;

    public CreateProductEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Post("/api/catalog/admin/products");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Products")
            .WithSummary("Admin: create new product (CAT-013)"));
    }

    public override async Task HandleAsync(CreateProductRequest req, CancellationToken ct)
    {
        var product = await _service.CreateAsync(req, ct);
        await SendCreatedAtAsync<GetProductByIdAdminEndpoint>(
            new { id = product.Id }, product, generateAbsoluteUrl: true, cancellation: ct);
    }
}
