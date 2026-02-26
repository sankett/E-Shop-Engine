using CatalogService.Application.Contracts;
using FastEndpoints;

namespace CatalogService.Endpoints.Products.Admin;

public class DeleteProductRequest
{
    public int Id { get; set; }
}

/// <summary>DELETE /api/catalog/admin/products/{id} — CAT-015</summary>
public class DeleteProductEndpoint : Endpoint<DeleteProductRequest>
{
    private readonly IProductService _service;

    public DeleteProductEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Delete("/api/catalog/admin/products/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Products")
            .WithSummary("Admin: delete product by ID (CAT-015)"));
    }

    public override async Task HandleAsync(DeleteProductRequest req, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(req.Id, ct);
        if (!deleted)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendNoContentAsync(ct);
    }
}
